namespace ShareholderVoting.Api.Contracts;

public sealed record RealtimeStrategyResponse(
    bool RedisEnabled,
    bool UseRedisBackplane,
    bool RequireStickySessions,
    string ScaleOutMode,
    string SignalRHubPath,
    string Notes);
