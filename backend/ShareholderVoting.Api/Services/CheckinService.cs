using Microsoft.EntityFrameworkCore;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Data;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Services;

public sealed class CheckinService(
    VotingDbContext dbContext,
    TicketService ticketService,
    AuditService auditService,
    QuorumService quorumService,
    SignalRService signalRService,
    IdempotencyService idempotencyService,
    WorkflowPolicyService workflowPolicyService,
    ProxyAuthorizationService proxyAuthorizationService,
    DistributedLockService distributedLockService)
{
    public async Task<CheckinResponse> CheckinAsync(CheckinRequest request, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var cached = await idempotencyService.GetCheckinResponseAsync(request.IdempotencyKey, cancellationToken);
            if (cached is not null)
            {
                return cached;
            }
        }

        await auditService.WriteAsync(
            AuditAction.CheckinAttempted,
            entityType: "TicketToken",
            entityId: "unknown",
            result: "ATTEMPT",
            meetingId: null,
            metadata: metadata,
            details: new { request.ScannerDeviceId },
            cancellationToken: cancellationToken,
            idempotencyKey: request.IdempotencyKey);

        var ticket = await ticketService.ResolveActiveTicketForCheckinAsync(request.Token, metadata, cancellationToken);
        var meeting = ticket.Meeting ?? throw new AppException("MEETING_NOT_FOUND", "Meeting not found.", StatusCodes.Status404NotFound);
        var snapshot = ticket.Snapshot ?? throw new AppException("SNAPSHOT_NOT_FOUND", "Snapshot not found.", StatusCodes.Status404NotFound);
        var proxy = await proxyAuthorizationService.GetActiveUsageAsync(meeting.Id, snapshot.Id, cancellationToken);

        if (meeting.Status != MeetingStatus.CheckinOpen)
        {
            throw new AppException("MEETING_NOT_OPEN_FOR_CHECKIN", "Meeting is not open for check-in.", StatusCodes.Status409Conflict);
        }

        if (!snapshot.AttendanceEligible)
        {
            throw new AppException("NOT_ELIGIBLE_FOR_ATTENDANCE", "Shareholder is not eligible for attendance.", StatusCodes.Status409Conflict);
        }

        await proxyAuthorizationService.EnsureAttendanceAllowedAsync(meeting.Id, snapshot.Id, cancellationToken);

        await using var lease = await distributedLockService.TryAcquireAsync(
            $"lock:checkin:{meeting.Id}:{snapshot.Id}",
            TimeSpan.FromSeconds(15),
            cancellationToken);
        if (lease is null)
        {
            throw new AppException("CHECKIN_CONCURRENT_REQUEST", "Another check-in request is processing for this shareholder.", StatusCodes.Status409Conflict);
        }

        var existing = await dbContext.CheckIns
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.MeetingId == meeting.Id && x.SnapshotId == snapshot.Id, cancellationToken);

        if (existing is not null)
        {
            var duplicateQuorum = await quorumService.GetLatestDtoAsync(meeting.Id, cancellationToken);

            var duplicateResponse = new CheckinResponse(
                "ALREADY_CHECKED_IN",
                meeting.Id,
                meeting.Code,
                snapshot.ShareholderCode,
                snapshot.ShareholderName,
                snapshot.VotingWeight,
                existing.CheckinTimeUtc,
                duplicateQuorum,
                proxy);

            await auditService.WriteAsync(
                AuditAction.CheckinDuplicate,
                nameof(Ticket),
                ticket.Id.ToString(),
                "SUCCESS",
                meeting.Id,
                metadata,
                new { ticket.Sid, snapshot.ShareholderCode },
                cancellationToken,
                snapshotId: snapshot.Id,
                ticketId: ticket.Id,
                idempotencyKey: request.IdempotencyKey);

            if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
            {
                await idempotencyService.StoreCheckinResponseAsync(request.IdempotencyKey, duplicateResponse, cancellationToken);
            }

            return duplicateResponse;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var checkIn = new CheckIn
            {
                MeetingId = meeting.Id,
                SnapshotId = snapshot.Id,
                TicketId = ticket.Id,
                CheckinTimeUtc = DateTime.UtcNow,
                CheckinMethod = "ADMIN_SCANNER",
                ScannerUserId = metadata.UserId,
                ScannerDeviceId = request.ScannerDeviceId,
                ClientIpHash = metadata.ClientIpHash,
                UserAgentHash = metadata.UserAgentHash,
                IdempotencyKey = request.IdempotencyKey,
                ResultCode = "SUCCESS",
                CreatedAtUtc = DateTime.UtcNow,
                CreatedByUserId = metadata.UserId
            };

            dbContext.CheckIns.Add(checkIn);

            workflowPolicyService.EnsureTicketTransitionAllowed(ticket.Status, TicketStatus.ApprovedForVote);
            ticket.CheckinAtUtc = checkIn.CheckinTimeUtc;
            ticket.ApprovedForVoteAtUtc = checkIn.CheckinTimeUtc;
            ticket.Status = TicketStatus.ApprovedForVote;
            ticket.UpdatedAtUtc = DateTime.UtcNow;
            ticket.UpdatedByUserId = metadata.UserId;

            await dbContext.SaveChangesAsync(cancellationToken);

            var quorumSnapshot = await quorumService.CaptureAsync(meeting.Id, "CHECKIN_SUCCESS", metadata.UserId, cancellationToken);

            await auditService.WriteAsync(
                AuditAction.CheckinSucceeded,
                nameof(Ticket),
                ticket.Id.ToString(),
                "SUCCESS",
                meeting.Id,
                metadata,
                new
                {
                    ticket.Sid,
                    snapshot.ShareholderCode,
                    snapshot.ShareholderName,
                    snapshot.VotingWeight,
                    checkIn.CheckinTimeUtc
                },
                cancellationToken,
                snapshotId: snapshot.Id,
                ticketId: ticket.Id,
                idempotencyKey: request.IdempotencyKey);

            await transaction.CommitAsync(cancellationToken);

            var response = new CheckinResponse(
                "SUCCESS",
                meeting.Id,
                meeting.Code,
                snapshot.ShareholderCode,
                snapshot.ShareholderName,
                snapshot.VotingWeight,
                checkIn.CheckinTimeUtc,
                new QuorumDto(
                    quorumSnapshot.PresentShareholders,
                    quorumSnapshot.EligibleShareholders,
                    quorumSnapshot.PresentShares,
                    quorumSnapshot.EligibleShares,
                    quorumSnapshot.QuorumPercentByShareholders,
                    quorumSnapshot.QuorumPercentByShares),
                proxy);

            await signalRService.PublishCheckinAsync(meeting.Id, response, cancellationToken);
            await signalRService.PublishQuorumAsync(meeting.Id, response.Quorum, cancellationToken);

            if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
            {
                await idempotencyService.StoreCheckinResponseAsync(request.IdempotencyKey, response, cancellationToken);
            }

            return response;
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);

            var duplicate = await dbContext.CheckIns
                .AsNoTracking()
                .SingleAsync(x => x.MeetingId == meeting.Id && x.SnapshotId == snapshot.Id, cancellationToken);

            var quorum = await quorumService.GetLatestDtoAsync(meeting.Id, cancellationToken);

            return new CheckinResponse(
                "ALREADY_CHECKED_IN",
                meeting.Id,
                meeting.Code,
                snapshot.ShareholderCode,
                snapshot.ShareholderName,
                snapshot.VotingWeight,
                duplicate.CheckinTimeUtc,
                quorum,
                proxy);
        }
    }
}
