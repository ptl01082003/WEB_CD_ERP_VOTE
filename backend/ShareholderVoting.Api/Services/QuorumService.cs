using Microsoft.EntityFrameworkCore;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Data;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Services;

public sealed class QuorumService(VotingDbContext dbContext)
{
    public async Task<QuorumSnapshot> CaptureAsync(long meetingId, string reason, long? userId, CancellationToken cancellationToken)
    {
        var eligibleQuery = dbContext.ShareholderSnapshots
            .Where(x => x.MeetingId == meetingId && x.AttendanceEligible);

        var presentSnapshotIds = await dbContext.CheckIns
            .Where(x => x.MeetingId == meetingId)
            .Select(x => x.SnapshotId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var eligibleShareholders = await eligibleQuery.CountAsync(cancellationToken);
        var eligibleShares = await eligibleQuery.SumAsync(x => x.VotingWeight, cancellationToken);

        var presentQuery = dbContext.ShareholderSnapshots
            .Where(x => x.MeetingId == meetingId && presentSnapshotIds.Contains(x.Id));

        var presentShareholders = await presentQuery.CountAsync(cancellationToken);
        var presentShares = await presentQuery.SumAsync(x => x.VotingWeight, cancellationToken);

        var snapshot = new QuorumSnapshot
        {
            MeetingId = meetingId,
            Reason = reason,
            PresentShareholders = presentShareholders,
            PresentShares = presentShares,
            EligibleShareholders = eligibleShareholders,
            EligibleShares = eligibleShares,
            QuorumPercentByShareholders = eligibleShareholders == 0 ? 0 : Math.Round((presentShareholders * 100m) / eligibleShareholders, 4),
            QuorumPercentByShares = eligibleShares == 0 ? 0 : Math.Round((presentShares * 100m) / eligibleShares, 4),
            CreatedAtUtc = DateTime.UtcNow,
            CreatedByUserId = userId
        };

        dbContext.QuorumSnapshots.Add(snapshot);
        await dbContext.SaveChangesAsync(cancellationToken);

        return snapshot;
    }

    public async Task<QuorumDto> GetLatestDtoAsync(long meetingId, CancellationToken cancellationToken)
    {
        var latest = await dbContext.QuorumSnapshots
            .AsNoTracking()
            .Where(x => x.MeetingId == meetingId)
            .OrderByDescending(x => x.CapturedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (latest is null)
        {
            latest = await CaptureAsync(meetingId, "INITIAL_LOAD", null, cancellationToken);
        }

        return new QuorumDto(
            latest.PresentShareholders,
            latest.EligibleShareholders,
            latest.PresentShares,
            latest.EligibleShares,
            latest.QuorumPercentByShareholders,
            latest.QuorumPercentByShares);
    }
}
