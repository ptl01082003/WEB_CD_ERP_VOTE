namespace ShareholderVoting.Api.Contracts;

public sealed record AuditLogResponse(
    long Id,
    long? MeetingId,
    long? UserId,
    string EntityType,
    string EntityId,
    string Action,
    string Result,
    string CorrelationId,
    DateTime CreatedAtUtc,
    string DetailsJson);
