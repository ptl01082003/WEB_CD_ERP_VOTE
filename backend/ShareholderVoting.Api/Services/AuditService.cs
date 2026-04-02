using System.Text.Json;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Data;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Services;

public sealed class AuditService(VotingDbContext dbContext)
{
    public async Task WriteAsync(
        AuditAction action,
        string entityType,
        string entityId,
        string result,
        long? meetingId,
        RequestMetadata metadata,
        object? details,
        CancellationToken cancellationToken,
        long? userId = null,
        long? snapshotId = null,
        long? ticketId = null,
        long? resolutionId = null,
        string? idempotencyKey = null)
    {
        var log = new AuditLog
        {
            MeetingId = meetingId,
            UserId = userId ?? metadata.UserId,
            SnapshotId = snapshotId,
            TicketId = ticketId,
            ResolutionId = resolutionId,
            EntityType = entityType,
            EntityId = entityId,
            Action = action,
            Result = result,
            CorrelationId = metadata.CorrelationId,
            IdempotencyKey = idempotencyKey,
            ClientIpHash = metadata.ClientIpHash,
            UserAgentHash = metadata.UserAgentHash,
            DetailsJson = JsonSerializer.Serialize(details ?? new { }),
            CreatedAtUtc = DateTime.UtcNow
        };

        dbContext.AuditLogs.Add(log);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
