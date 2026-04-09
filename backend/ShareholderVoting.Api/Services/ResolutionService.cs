using Microsoft.EntityFrameworkCore;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Data;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Services;

public sealed class ResolutionService(
    VotingDbContext dbContext,
    AuditService auditService,
    SignalRService signalRService,
    WorkflowPolicyService workflowPolicyService)
{
    public async Task<IReadOnlyCollection<ResolutionResponse>> ListByMeetingAsync(long meetingId, CancellationToken cancellationToken)
    {
        var resolutions = await dbContext.Resolutions
            .AsNoTracking()
            .Include(x => x.Options.OrderBy(o => o.DisplayOrder))
            .Where(x => x.MeetingId == meetingId)
            .OrderBy(x => x.DisplayOrder)
            .ToListAsync(cancellationToken);

        return resolutions.Select(ToResponse).ToList();
    }

    public async Task<ResolutionResponse> CreateAsync(long meetingId, CreateResolutionRequest request, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var meeting = await dbContext.Meetings.SingleOrDefaultAsync(x => x.Id == meetingId, cancellationToken)
            ?? throw new AppException("MEETING_NOT_FOUND", "Meeting not found.", StatusCodes.Status404NotFound);

        if (!meeting.SnapshotFrozenAtUtc.HasValue)
        {
            throw new AppException("SNAPSHOT_NOT_FROZEN", "Snapshot must be frozen before creating resolution.", StatusCodes.Status409Conflict);
        }

        var exists = await dbContext.Resolutions.AnyAsync(x => x.MeetingId == meetingId && x.Code == request.Code, cancellationToken);
        if (exists)
        {
            throw new AppException("RESOLUTION_CODE_EXISTS", $"Resolution code '{request.Code}' already exists.");
        }

        ValidateVoteDefinition(request);

        var resolution = new Resolution
        {
            MeetingId = meetingId,
            Code = request.Code.Trim(),
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            DisplayOrder = request.DisplayOrder,
            VoteType = request.VoteType,
            MinSelections = request.MinSelections,
            MaxSelections = request.MaxSelections,
            ThresholdPercent = request.ThresholdPercent,
            DenominatorRule = request.DenominatorRule,
            AllowRevote = request.AllowRevote,
            Status = ResolutionStatus.Draft,
            CreatedAtUtc = DateTime.UtcNow,
            CreatedByUserId = metadata.UserId
        };

        foreach (var option in request.Options.OrderBy(x => x.DisplayOrder))
        {
            resolution.Options.Add(new ResolutionOption
            {
                Code = option.Code.Trim(),
                Label = option.Label.Trim(),
                DisplayOrder = option.DisplayOrder,
                CountsAsAbstain = option.CountsAsAbstain,
                CountsAsAgainst = option.CountsAsAgainst,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow,
                CreatedByUserId = metadata.UserId
            });
        }

        dbContext.Resolutions.Add(resolution);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            AuditAction.MeetingCreated,
            nameof(Resolution),
            resolution.Id.ToString(),
            "SUCCESS",
            meetingId,
            metadata,
            new { resolution.Code, resolution.Title, resolution.VoteType, OptionCount = resolution.Options.Count },
            cancellationToken,
            resolutionId: resolution.Id);

        return ToResponse(resolution);
    }

    public async Task<ResolutionResponse> UpdateStatusAsync(long resolutionId, UpdateResolutionStatusRequest request, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var resolution = await dbContext.Resolutions
            .Include(x => x.Meeting)
            .Include(x => x.Options.OrderBy(o => o.DisplayOrder))
            .SingleOrDefaultAsync(x => x.Id == resolutionId, cancellationToken)
            ?? throw new AppException("RESOLUTION_NOT_FOUND", "Resolution not found.", StatusCodes.Status404NotFound);

        workflowPolicyService.EnsureResolutionTransitionAllowed(resolution.Status, request.Status);

        var utcNow = DateTime.UtcNow;
        resolution.Status = request.Status;
        resolution.UpdatedAtUtc = utcNow;
        resolution.UpdatedByUserId = metadata.UserId;

        if (request.Status == ResolutionStatus.Open)
        {
            resolution.OpenedAtUtc ??= utcNow;
            if (resolution.Meeting is not null)
            {
                resolution.Meeting.Status = MeetingStatus.VotingInProgress;
                resolution.Meeting.VotingOpenAtUtc ??= utcNow;
                resolution.Meeting.UpdatedAtUtc = utcNow;
                resolution.Meeting.UpdatedByUserId = metadata.UserId;
            }
        }

        if (request.Status == ResolutionStatus.Closed)
        {
            resolution.ClosedAtUtc ??= utcNow;
        }

        if (request.Status == ResolutionStatus.Finalized)
        {
            resolution.FinalizedAtUtc ??= utcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            request.Status == ResolutionStatus.Open ? AuditAction.ResolutionOpened : AuditAction.ResolutionClosed,
            nameof(Resolution),
            resolution.Id.ToString(),
            "SUCCESS",
            resolution.MeetingId,
            metadata,
            new { resolution.Code, Status = request.Status.ToString() },
            cancellationToken,
            resolutionId: resolution.Id);

        await signalRService.PublishResolutionStatusAsync(resolution.MeetingId, resolution.Id, request.Status.ToString(), cancellationToken);
        return ToResponse(resolution);
    }

    public async Task<ResolutionResultResponse> GetResultAsync(long resolutionId, CancellationToken cancellationToken)
    {
        var resolution = await dbContext.Resolutions
            .AsNoTracking()
            .Include(x => x.Options.OrderBy(o => o.DisplayOrder))
            .SingleOrDefaultAsync(x => x.Id == resolutionId, cancellationToken)
            ?? throw new AppException("RESOLUTION_NOT_FOUND", "Resolution not found.", StatusCodes.Status404NotFound);

        var aggregates = await dbContext.VoteAggregates
            .AsNoTracking()
            .Where(x => x.ResolutionId == resolutionId)
            .ToListAsync(cancellationToken);

        var denominator = await ResolveDenominatorAsync(resolution, cancellationToken);
        var optionDtos = resolution.Options
            .OrderBy(x => x.DisplayOrder)
            .Select(option =>
            {
                var aggregate = aggregates.SingleOrDefault(x => x.ResolutionOptionId == option.Id);
                var weight = aggregate?.AggregatedWeight ?? 0m;
                return new ResolutionAggregateOptionDto(
                    option.Id,
                    option.Code,
                    option.Label,
                    option.CountsAsAbstain,
                    option.CountsAsAgainst,
                    aggregate?.VoteCount ?? 0,
                    weight,
                    denominator == 0 ? 0 : Math.Round(weight * 100m / denominator, 4));
            })
            .ToList();

        var passedWeight = optionDtos
            .Where(x => !x.CountsAsAbstain && !x.CountsAsAgainst)
            .Sum(x => x.AggregatedWeight);

        var passed = resolution.ThresholdPercent.HasValue
            && denominator > 0
            && Math.Round(passedWeight * 100m / denominator, 4) >= resolution.ThresholdPercent.Value;

        return new ResolutionResultResponse(
            resolution.Id,
            resolution.Code,
            resolution.Title,
            resolution.Status,
            denominator,
            resolution.ThresholdPercent,
            passed,
            optionDtos,
            DateTime.UtcNow);
    }

    public async Task RebuildAggregateAsync(long resolutionId, long? userId, CancellationToken cancellationToken)
    {
        var resolution = await dbContext.Resolutions
            .Include(x => x.Options)
            .SingleOrDefaultAsync(x => x.Id == resolutionId, cancellationToken)
            ?? throw new AppException("RESOLUTION_NOT_FOUND", "Resolution not found.", StatusCodes.Status404NotFound);

        var rows = await dbContext.VoteSelections
            .AsNoTracking()
            .Include(x => x.Vote)
            .Where(x => x.Vote!.ResolutionId == resolutionId && x.Vote.Status == "VALID")
            .GroupBy(x => x.ResolutionOptionId)
            .Select(group => new
            {
                ResolutionOptionId = group.Key,
                VoteCount = group.Select(x => x.VoteId).Distinct().Count(),
                AggregatedWeight = group.Sum(x => x.SelectedWeight)
            })
            .ToListAsync(cancellationToken);

        var existing = await dbContext.VoteAggregates
            .Where(x => x.ResolutionId == resolutionId)
            .ToListAsync(cancellationToken);

        dbContext.VoteAggregates.RemoveRange(existing);

        foreach (var option in resolution.Options)
        {
            var row = rows.SingleOrDefault(x => x.ResolutionOptionId == option.Id);
            dbContext.VoteAggregates.Add(new VoteAggregate
            {
                MeetingId = resolution.MeetingId,
                ResolutionId = resolutionId,
                ResolutionOptionId = option.Id,
                VoteCount = row?.VoteCount ?? 0,
                AggregatedWeight = row?.AggregatedWeight ?? 0m,
                LastUpdatedAtUtc = DateTime.UtcNow,
                Version = DateTime.UtcNow.Ticks,
                CreatedAtUtc = DateTime.UtcNow,
                CreatedByUserId = userId
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<decimal> ResolveDenominatorAsync(Resolution resolution, CancellationToken cancellationToken)
    {
        return resolution.DenominatorRule switch
        {
            DenominatorRule.EligibleShares => await dbContext.ShareholderSnapshots
                .Where(x => x.MeetingId == resolution.MeetingId && x.VotingEligible)
                .SumAsync(x => x.VotingWeight, cancellationToken),
            DenominatorRule.ValidVotesExcludingAbstain => await dbContext.VoteSelections
                .AsNoTracking()
                .Include(x => x.Vote)
                .Include(x => x.ResolutionOption)
                .Where(x => x.Vote!.ResolutionId == resolution.Id
                            && x.Vote.Status == "VALID"
                            && !x.ResolutionOption!.CountsAsAbstain)
                .SumAsync(x => x.SelectedWeight, cancellationToken),
            DenominatorRule.ValidVotesIncludingAbstain => await dbContext.VoteSelections
                .AsNoTracking()
                .Include(x => x.Vote)
                .Where(x => x.Vote!.ResolutionId == resolution.Id && x.Vote.Status == "VALID")
                .SumAsync(x => x.SelectedWeight, cancellationToken),
            _ => await dbContext.CheckIns
                .Where(x => x.MeetingId == resolution.MeetingId)
                .Join(dbContext.ShareholderSnapshots,
                    checkIn => checkIn.SnapshotId,
                    snapshot => snapshot.Id,
                    (_, snapshot) => snapshot.VotingWeight)
                .SumAsync(cancellationToken)
        };
    }

    private static void ValidateVoteDefinition(CreateResolutionRequest request)
    {
        if (request.Options.Select(x => x.Code.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != request.Options.Count)
        {
            throw new AppException("RESOLUTION_OPTION_CODE_DUPLICATE", "Resolution option codes must be unique.");
        }

        if (request.VoteType == VoteType.SingleChoice)
        {
            request.MinSelections = 1;
            request.MaxSelections = 1;
        }
        else
        {
            request.MinSelections ??= 1;
            request.MaxSelections ??= request.Options.Count;
        }

        if (request.MinSelections <= 0 || request.MaxSelections <= 0 || request.MinSelections > request.MaxSelections)
        {
            throw new AppException("RESOLUTION_SELECTION_INVALID", "Invalid min/max selections.");
        }

        if (request.MaxSelections > request.Options.Count)
        {
            throw new AppException("RESOLUTION_SELECTION_INVALID", "Max selections cannot exceed available options.");
        }
    }

    private static ResolutionResponse ToResponse(Resolution resolution)
    {
        return new ResolutionResponse(
            resolution.Id,
            resolution.MeetingId,
            resolution.Code,
            resolution.Title,
            resolution.Description,
            resolution.DisplayOrder,
            resolution.Status,
            resolution.VoteType,
            resolution.MinSelections,
            resolution.MaxSelections,
            resolution.ThresholdPercent,
            resolution.DenominatorRule,
            resolution.AllowRevote,
            resolution.OpenedAtUtc,
            resolution.ClosedAtUtc,
            resolution.Options.OrderBy(x => x.DisplayOrder)
                .Select(option => new ResolutionOptionResponse(
                    option.Id,
                    option.Code,
                    option.Label,
                    option.DisplayOrder,
                    option.CountsAsAbstain,
                    option.CountsAsAgainst,
                    option.IsActive))
                .ToList());
    }
}
