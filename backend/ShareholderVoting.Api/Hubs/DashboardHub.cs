using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ShareholderVoting.Api.Hubs;

[Authorize]
public sealed class DashboardHub : Hub
{
    public static string MeetingGroup(long meetingId) => $"meeting:{meetingId}";

    public Task JoinMeeting(long meetingId)
    {
        return Groups.AddToGroupAsync(Context.ConnectionId, MeetingGroup(meetingId));
    }
}
