using Microsoft.Extensions.Options;
using ShareholderVoting.Api.Configuration;
using ShareholderVoting.Api.Contracts;

namespace ShareholderVoting.Api.Services;

public sealed class InfrastructureService(
    IOptions<RedisOptions> redisOptions,
    IOptions<RealtimeOptions> realtimeOptions)
{
    public RealtimeStrategyResponse GetRealtimeStrategy()
    {
        var redis = redisOptions.Value;
        var realtime = realtimeOptions.Value;

        return new RealtimeStrategyResponse(
            redis.Enabled,
            realtime.UseRedisBackplane,
            realtime.RequireStickySessions,
            realtime.ScaleOutMode,
            "/hubs/dashboard",
            realtime.Notes);
    }
}
