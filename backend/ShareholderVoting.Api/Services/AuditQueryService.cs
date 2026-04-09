using Microsoft.EntityFrameworkCore;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Data;

namespace ShareholderVoting.Api.Services;

public sealed class AuditQueryService(VotingDbContext dbContext)
{
    public async Task<IReadOnlyCollection<AuditLogResponse>> ListByMeetingAsync(long meetingId, int take, CancellationToken cancellationToken)
    {
        take = Math.Clamp(take, 1, 500);

        return await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.MeetingId == meetingId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(take)
            .Select(x => new AuditLogResponse(
                x.Id,
                x.MeetingId,
                x.UserId,
                x.EntityType,
                x.EntityId,
                x.Action.ToString(),
                x.Result,
                x.CorrelationId,
                x.CreatedAtUtc,
                x.DetailsJson))
            .ToListAsync(cancellationToken);
    }
}
