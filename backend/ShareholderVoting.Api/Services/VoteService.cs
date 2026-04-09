using Microsoft.EntityFrameworkCore;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Data;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Services;

public sealed class VoteService(
    VotingDbContext dbContext,
    TicketService ticketService,
    ResolutionService resolutionService,
    AuditService auditService,
    SignalRService signalRService,
    WorkflowPolicyService workflowPolicyService,
    ProxyAuthorizationService proxyAuthorizationService,
    IdempotencyService idempotencyService,
    DistributedLockService distributedLockService)
{
    public async Task<VoteReceiptResponse> CastAsync(CastVoteRequest request, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var cached = await idempotencyService.GetVoteResponseAsync(request.IdempotencyKey, cancellationToken);
            if (cached is not null)
            {
                return cached;
            }
        }

        var ticket = await ticketService.ResolveActiveTicketForVoteAsync(request.Token, metadata, cancellationToken);
        var snapshot = ticket.Snapshot ?? throw new AppException("SNAPSHOT_NOT_FOUND", "Snapshot not found.", StatusCodes.Status404NotFound);
        var meeting = ticket.Meeting ?? throw new AppException("MEETING_NOT_FOUND", "Meeting not found.", StatusCodes.Status404NotFound);
        var proxy = await proxyAuthorizationService.EnsureVoteAllowedAsync(meeting.Id, snapshot.Id, cancellationToken);

        if (!snapshot.VotingEligible)
        {
            throw new AppException("NOT_ELIGIBLE_FOR_VOTE", "Shareholder is not eligible for voting.", StatusCodes.Status409Conflict);
        }

        var resolution = await dbContext.Resolutions
            .Include(x => x.Options.OrderBy(o => o.DisplayOrder))
            .SingleOrDefaultAsync(x => x.Id == request.ResolutionId && x.MeetingId == meeting.Id, cancellationToken)
            ?? throw new AppException("RESOLUTION_NOT_FOUND", "Resolution not found.", StatusCodes.Status404NotFound);

        if (resolution.Status != ResolutionStatus.Open)
        {
            throw new AppException("RESOLUTION_NOT_OPEN", "Resolution is not open for voting.", StatusCodes.Status409Conflict);
        }

        var selectedOptionIds = request.OptionIds.Distinct().ToList();
        ValidateSelections(resolution, selectedOptionIds);

        var existingVotes = await dbContext.Votes
            .Where(x => x.ResolutionId == resolution.Id && x.SnapshotId == snapshot.Id)
            .OrderByDescending(x => x.VoteRound)
            .ToListAsync(cancellationToken);

        if (existingVotes.Count > 0 && !resolution.AllowRevote)
        {
            throw new AppException("ALREADY_VOTED", "Shareholder already voted for this resolution.", StatusCodes.Status409Conflict);
        }

        var activeOptions = resolution.Options
            .Where(x => x.IsActive)
            .ToDictionary(x => x.Id);

        if (selectedOptionIds.Any(x => !activeOptions.ContainsKey(x)))
        {
            throw new AppException("VOTE_OPTION_INVALID", "Selected options are invalid for this resolution.");
        }

        await using var lease = await distributedLockService.TryAcquireAsync(
            $"lock:vote:{meeting.Id}:{resolution.Id}:{snapshot.Id}",
            TimeSpan.FromSeconds(15),
            cancellationToken);
        if (lease is null)
        {
            throw new AppException("VOTE_CONCURRENT_REQUEST", "Another vote request is processing for this shareholder and resolution.", StatusCodes.Status409Conflict);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        Vote vote;
        int voteRound;
        DateTime submittedAt;
        try
        {
            foreach (var existing in existingVotes.Where(x => x.Status == "VALID"))
            {
                existing.Status = "SUPERSEDED";
                existing.UpdatedAtUtc = DateTime.UtcNow;
                existing.UpdatedByUserId = metadata.UserId;
            }

            voteRound = existingVotes.Count == 0 ? 1 : existingVotes.Max(x => x.VoteRound) + 1;
            submittedAt = DateTime.UtcNow;
            vote = new Vote
            {
                MeetingId = meeting.Id,
                ResolutionId = resolution.Id,
                SnapshotId = snapshot.Id,
                TicketId = ticket.Id,
                VoteRound = voteRound,
                Weight = snapshot.VotingWeight,
                Status = "VALID",
                SubmittedAtUtc = submittedAt,
                SubmittedIpHash = metadata.ClientIpHash,
                SubmittedUserAgentHash = metadata.UserAgentHash,
                IdempotencyKey = request.IdempotencyKey,
                SubmittedByUserId = metadata.UserId,
                CreatedAtUtc = submittedAt,
                CreatedByUserId = metadata.UserId
            };

            dbContext.Votes.Add(vote);
            await dbContext.SaveChangesAsync(cancellationToken);

            foreach (var optionId in selectedOptionIds)
            {
                dbContext.VoteSelections.Add(new VoteSelection
                {
                    VoteId = vote.Id,
                    ResolutionOptionId = optionId,
                    SelectedWeight = snapshot.VotingWeight,
                    CreatedAtUtc = submittedAt,
                    CreatedByUserId = metadata.UserId
                });
            }

            workflowPolicyService.EnsureTicketTransitionAllowed(ticket.Status, TicketStatus.Voted);
            ticket.Status = TicketStatus.Voted;
            ticket.LastVoteAtUtc = submittedAt;
            ticket.UpdatedAtUtc = submittedAt;
            ticket.UpdatedByUserId = metadata.UserId;

            await dbContext.SaveChangesAsync(cancellationToken);
            await resolutionService.RebuildAggregateAsync(resolution.Id, metadata.UserId, cancellationToken);

            await auditService.WriteAsync(
                AuditAction.VoteSubmitted,
                nameof(Vote),
                vote.Id.ToString(),
                "SUCCESS",
                meeting.Id,
                metadata,
                new
                {
                    resolution.Code,
                    snapshot.ShareholderCode,
                    vote.Weight,
                    vote.VoteRound,
                    request.OptionIds
                },
                cancellationToken,
                snapshotId: snapshot.Id,
                ticketId: ticket.Id,
                resolutionId: resolution.Id,
                idempotencyKey: request.IdempotencyKey);

            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);

            if (!resolution.AllowRevote)
            {
                throw new AppException("ALREADY_VOTED", "Shareholder already voted for this resolution.", StatusCodes.Status409Conflict);
            }

            throw;
        }

        var aggregate = await resolutionService.GetResultAsync(resolution.Id, cancellationToken);
        await signalRService.PublishVoteAggregateAsync(meeting.Id, aggregate, cancellationToken);

        var response = new VoteReceiptResponse(
            "SUCCESS",
            meeting.Id,
            meeting.Code,
            resolution.Id,
            resolution.Code,
            snapshot.Id,
            snapshot.ShareholderCode,
            snapshot.VotingWeight,
            voteRound,
            submittedAt,
            selectedOptionIds,
            aggregate,
            proxy);

        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            await idempotencyService.StoreVoteResponseAsync(request.IdempotencyKey, response, cancellationToken);
        }

        return response;
    }

    private static void ValidateSelections(Resolution resolution, List<long> selectedOptionIds)
    {
        if (selectedOptionIds.Count == 0)
        {
            throw new AppException("VOTE_SELECTION_REQUIRED", "At least one option must be selected.");
        }

        if (resolution.VoteType == VoteType.SingleChoice && selectedOptionIds.Count != 1)
        {
            throw new AppException("VOTE_SINGLE_CHOICE_INVALID", "Single choice resolution requires exactly one option.");
        }

        if (resolution.MinSelections.HasValue && selectedOptionIds.Count < resolution.MinSelections.Value)
        {
            throw new AppException("VOTE_MIN_SELECTIONS_INVALID", $"At least {resolution.MinSelections.Value} option(s) must be selected.");
        }

        if (resolution.MaxSelections.HasValue && selectedOptionIds.Count > resolution.MaxSelections.Value)
        {
            throw new AppException("VOTE_MAX_SELECTIONS_INVALID", $"At most {resolution.MaxSelections.Value} option(s) can be selected.");
        }
    }
}
