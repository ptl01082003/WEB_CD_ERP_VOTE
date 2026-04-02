using Microsoft.EntityFrameworkCore;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Data;

namespace ShareholderVoting.Api.Services;

public sealed class DashboardService(
    VotingDbContext dbContext,
    QuorumService quorumService)
{
    public async Task<DashboardResponse> GetAsync(long meetingId, CancellationToken cancellationToken)
    {
        var meeting = await dbContext.Meetings.AsNoTracking().SingleOrDefaultAsync(x => x.Id == meetingId, cancellationToken)
            ?? throw new AppException("MEETING_NOT_FOUND", "Meeting not found.", StatusCodes.Status404NotFound);

        var quorum = await quorumService.GetLatestDtoAsync(meetingId, cancellationToken);

        var recentCheckins = await dbContext.CheckIns
            .AsNoTracking()
            .Include(x => x.Snapshot)
            .Where(x => x.MeetingId == meetingId)
            .OrderByDescending(x => x.CheckinTimeUtc)
            .Take(20)
            .Select(x => new RecentCheckinDto(
                x.Snapshot!.ShareholderCode,
                x.Snapshot.ShareholderName,
                x.Snapshot.VotingWeight,
                x.CheckinTimeUtc,
                x.ResultCode))
            .ToListAsync(cancellationToken);

        return new DashboardResponse(
            meeting.Id,
            meeting.Code,
            meeting.Name,
            meeting.Status.ToString(),
            quorum,
            recentCheckins);
    }
}
