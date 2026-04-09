using Microsoft.AspNetCore.SignalR;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Hubs;

namespace ShareholderVoting.Api.Services;

public sealed class SignalRService(IHubContext<DashboardHub> hubContext)
{
    public Task PublishCheckinAsync(long meetingId, CheckinResponse response, CancellationToken cancellationToken = default)
    {
        return hubContext.Clients.Group(DashboardHub.MeetingGroup(meetingId))
            .SendAsync("meeting.checkin.updated", response, cancellationToken);
    }

    public Task PublishQuorumAsync(long meetingId, QuorumDto quorum, CancellationToken cancellationToken = default)
    {
        return hubContext.Clients.Group(DashboardHub.MeetingGroup(meetingId))
            .SendAsync("meeting.quorum.updated", quorum, cancellationToken);
    }

    public Task PublishVoteAggregateAsync(long meetingId, ResolutionResultResponse aggregate, CancellationToken cancellationToken = default)
    {
        return hubContext.Clients.Group(DashboardHub.MeetingGroup(meetingId))
            .SendAsync("meeting.vote.aggregate.updated", aggregate, cancellationToken);
    }

    public Task PublishResolutionStatusAsync(long meetingId, long resolutionId, string status, CancellationToken cancellationToken = default)
    {
        return hubContext.Clients.Group(DashboardHub.MeetingGroup(meetingId))
            .SendAsync("meeting.resolution.status.updated", new { resolutionId, status }, cancellationToken);
    }
}
