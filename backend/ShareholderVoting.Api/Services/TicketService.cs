using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Configuration;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Data;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Services;

public sealed class TicketService(
    VotingDbContext dbContext,
    TicketTokenService ticketTokenService,
    AuditService auditService,
    IOptions<PlatformOptions> platformOptions,
    WorkflowPolicyService workflowPolicyService,
    ProxyAuthorizationService proxyAuthorizationService)
{
    public async Task<GenerateTicketsResponse> GenerateAsync(long meetingId, GenerateTicketsRequest request, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var meeting = await dbContext.Meetings.SingleOrDefaultAsync(x => x.Id == meetingId, cancellationToken)
            ?? throw new AppException("MEETING_NOT_FOUND", "Meeting not found.", StatusCodes.Status404NotFound);

        if (!meeting.SnapshotFrozenAtUtc.HasValue)
        {
            throw new AppException("SNAPSHOT_NOT_FROZEN", "Snapshot must be frozen before generating tickets.");
        }

        var snapshots = await dbContext.ShareholderSnapshots
            .AsNoTracking()
            .Where(x => x.MeetingId == meetingId)
            .OrderBy(x => x.ShareholderCode)
            .ToListAsync(cancellationToken);

        if (snapshots.Count == 0)
        {
            throw new AppException("SNAPSHOT_EMPTY", "No snapshots available to generate tickets.");
        }

        var existing = await dbContext.Tickets
            .Where(x => x.MeetingId == meetingId)
            .ToDictionaryAsync(x => x.SnapshotId, cancellationToken);

        var expireAt = request.ExpiresAtUtc ?? DateTime.UtcNow.AddHours(24);
        var portalBaseUrl = string.IsNullOrWhiteSpace(request.PortalBaseUrl)
            ? platformOptions.Value.BaseCheckinUrl
            : request.PortalBaseUrl!;

        var createdTickets = new List<Ticket>();
        foreach (var snapshot in snapshots)
        {
            if (existing.ContainsKey(snapshot.Id))
            {
                continue;
            }

            createdTickets.Add(new Ticket
            {
                MeetingId = meetingId,
                SnapshotId = snapshot.Id,
                Sid = $"SID-{meeting.Code}-{snapshot.ShareholderCode}-{Guid.NewGuid():N}",
                TokenHash = $"PENDING-{Guid.NewGuid():N}",
                ExpiresAtUtc = expireAt,
                TokenType = TicketTokenType.CheckinPortal,
                Status = TicketStatus.New,
                CreatedAtUtc = DateTime.UtcNow,
                CreatedByUserId = metadata.UserId
            });
        }

        if (createdTickets.Count > 0)
        {
            dbContext.Tickets.AddRange(createdTickets);
            await dbContext.SaveChangesAsync(cancellationToken);

            foreach (var ticket in createdTickets)
            {
                var generated = ticketTokenService.Generate(meetingId, meeting.Code, ticket);
                ticket.TokenHash = generated.TokenHash;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var latestTickets = await dbContext.Tickets
            .AsNoTracking()
            .Include(x => x.Snapshot)
            .Where(x => x.MeetingId == meetingId)
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);

        var previews = new List<TicketPreviewDto>();
        foreach (var ticket in latestTickets)
        {
            var rawToken = ticketTokenService.Generate(meetingId, meeting.Code, ticket).RawToken;
            var checkinUrl = $"{portalBaseUrl.TrimEnd('/')}?t={Uri.EscapeDataString(rawToken)}";

            previews.Add(new TicketPreviewDto(
                ticket.Id,
                ticket.Sid,
                ticket.Snapshot!.ShareholderCode,
                ticket.Snapshot.ShareholderName,
                ticket.ExpiresAtUtc,
                checkinUrl,
                request.IncludeRawTokensInResponse ? rawToken : null));
        }

        await auditService.WriteAsync(
            AuditAction.TicketGenerated,
            nameof(Meeting),
            meeting.Id.ToString(),
            "SUCCESS",
            meetingId,
            metadata,
            new { GeneratedCount = createdTickets.Count, TotalTickets = previews.Count },
            cancellationToken);

        return new GenerateTicketsResponse(meetingId, createdTickets.Count, previews);
    }

    public async Task RevokeAsync(long ticketId, RevokeTicketRequest request, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var ticket = await dbContext.Tickets.SingleOrDefaultAsync(x => x.Id == ticketId, cancellationToken)
            ?? throw new AppException("TICKET_NOT_FOUND", "Ticket not found.", StatusCodes.Status404NotFound);

        workflowPolicyService.EnsureTicketTransitionAllowed(ticket.Status, TicketStatus.Revoked);
        ticket.Status = TicketStatus.Revoked;
        ticket.RevokedAtUtc = DateTime.UtcNow;
        ticket.RevokedBy = metadata.UserId;
        ticket.RevokedReason = request.Reason;
        ticket.UpdatedAtUtc = DateTime.UtcNow;
        ticket.UpdatedByUserId = metadata.UserId;

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            AuditAction.TicketRevoked,
            nameof(Ticket),
            ticket.Id.ToString(),
            "SUCCESS",
            ticket.MeetingId,
            metadata,
            new { ticket.Sid, request.Reason },
            cancellationToken,
            ticketId: ticket.Id,
            snapshotId: ticket.SnapshotId);
    }

    public async Task<PortalAccessResponse> ResolvePortalAsync(string rawToken, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var validation = ticketTokenService.Validate(rawToken);
        if (!validation.IsValid)
        {
            throw new AppException(validation.ErrorCode!, validation.ErrorMessage!, validation.ErrorCode == "TOKEN_EXPIRED"
                ? StatusCodes.Status410Gone
                : StatusCodes.Status401Unauthorized);
        }

        var payload = validation.Payload!;
        var ticket = await dbContext.Tickets
            .Include(x => x.Meeting)
            .Include(x => x.Snapshot)
            .SingleOrDefaultAsync(x => x.Sid == payload.Sid, cancellationToken);

        if (ticket is null || !SecurityHelpers.SlowEquals(ticket.TokenHash, validation.TokenHash))
        {
            throw new AppException("TOKEN_INVALID", "Token is not mapped to an active ticket.", StatusCodes.Status401Unauthorized);
        }

        if (ticket.Status == TicketStatus.Revoked)
        {
            throw new AppException("TICKET_REVOKED", "Ticket has been revoked.", StatusCodes.Status410Gone);
        }

        if (ticket.ExpiresAtUtc <= DateTime.UtcNow)
        {
            if (ticket.Status != TicketStatus.Expired)
            {
                workflowPolicyService.EnsureTicketTransitionAllowed(ticket.Status, TicketStatus.Expired);
                ticket.Status = TicketStatus.Expired;
                ticket.UpdatedAtUtc = DateTime.UtcNow;
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            throw new AppException("TOKEN_EXPIRED", "Ticket has expired.", StatusCodes.Status410Gone);
        }

        ticket.LastAccessAtUtc = DateTime.UtcNow;
        ticket.LastAccessIpHash = metadata.ClientIpHash;
        ticket.LastAccessUserAgentHash = metadata.UserAgentHash;
        await dbContext.SaveChangesAsync(cancellationToken);

        var openResolutionCount = await dbContext.Resolutions.CountAsync(
            x => x.MeetingId == ticket.MeetingId && x.Status == ResolutionStatus.Open,
            cancellationToken);
        var proxy = await proxyAuthorizationService.GetActiveUsageAsync(ticket.MeetingId, ticket.Snapshot!.Id, cancellationToken);

        var canVote = ticket.Status is TicketStatus.ApprovedForVote or TicketStatus.Voted;
        if (proxy?.Scope == ProxyScope.AttendanceOnly)
        {
            canVote = false;
        }

        return new PortalAccessResponse(
            new PortalMeetingDto(
                ticket.Meeting!.Id,
                ticket.Meeting.Code,
                ticket.Meeting.Name,
                ticket.Meeting.ScheduledAtUtc,
                ticket.Meeting.Status),
            new PortalTicketDto(
                ticket.Id,
                ticket.Status,
                ticket.CheckinAtUtc.HasValue,
                canVote,
                ticket.ExpiresAtUtc,
                ticket.CheckinAtUtc),
            new PortalShareholderDto(
                ticket.Snapshot!.Id,
                ticket.Snapshot.ShareholderCode,
                ticket.Snapshot.ShareholderName,
                ticket.Snapshot.ShareQuantity,
                ticket.Snapshot.VotingWeight),
            openResolutionCount,
            proxy);
    }

    public async Task<Ticket> ResolveActiveTicketForCheckinAsync(string rawToken, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var validation = ticketTokenService.Validate(rawToken);
        if (!validation.IsValid)
        {
            throw new AppException(validation.ErrorCode!, validation.ErrorMessage!, validation.ErrorCode == "TOKEN_EXPIRED"
                ? StatusCodes.Status410Gone
                : StatusCodes.Status401Unauthorized);
        }

        var payload = validation.Payload!;
        var ticket = await dbContext.Tickets
            .Include(x => x.Meeting)
            .Include(x => x.Snapshot)
            .SingleOrDefaultAsync(x => x.Sid == payload.Sid, cancellationToken);

        if (ticket is null || !SecurityHelpers.SlowEquals(ticket.TokenHash, validation.TokenHash))
        {
            throw new AppException("TOKEN_INVALID", "Token is not mapped to an active ticket.", StatusCodes.Status401Unauthorized);
        }

        if (ticket.Status == TicketStatus.Revoked)
        {
            throw new AppException("TICKET_REVOKED", "Ticket has been revoked.", StatusCodes.Status410Gone);
        }

        if (ticket.ExpiresAtUtc <= DateTime.UtcNow)
        {
            if (ticket.Status != TicketStatus.Expired)
            {
                workflowPolicyService.EnsureTicketTransitionAllowed(ticket.Status, TicketStatus.Expired);
                ticket.Status = TicketStatus.Expired;
                ticket.UpdatedAtUtc = DateTime.UtcNow;
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            throw new AppException("TOKEN_EXPIRED", "Ticket has expired.", StatusCodes.Status410Gone);
        }

        ticket.LastAccessAtUtc = DateTime.UtcNow;
        ticket.LastAccessIpHash = metadata.ClientIpHash;
        ticket.LastAccessUserAgentHash = metadata.UserAgentHash;

        await dbContext.SaveChangesAsync(cancellationToken);

        return ticket;
    }

    public async Task<Ticket> ResolveActiveTicketForVoteAsync(string rawToken, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var ticket = await ResolveActiveTicketForCheckinAsync(rawToken, metadata, cancellationToken);

        if (ticket.Status is not TicketStatus.ApprovedForVote and not TicketStatus.Voted)
        {
            throw new AppException("TICKET_NOT_READY_FOR_VOTE", "Ticket is not approved for voting.", StatusCodes.Status409Conflict);
        }

        if (!ticket.CheckinAtUtc.HasValue)
        {
            throw new AppException("CHECKIN_REQUIRED", "Shareholder must check in before voting.", StatusCodes.Status409Conflict);
        }

        return ticket;
    }
}
