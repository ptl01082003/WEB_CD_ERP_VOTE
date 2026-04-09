using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using ShareholderVoting.Api.Configuration;

namespace ShareholderVoting.Api.Health;

public sealed class RedisDependencyHealthCheck(
    IDistributedCache distributedCache,
    IOptions<RedisOptions> redisOptions) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var options = redisOptions.Value;
        if (!options.Enabled)
        {
            return HealthCheckResult.Healthy("Redis is disabled; distributed memory cache is active.");
        }

        const string probeKey = "health:redis:probe";
        var value = DateTime.UtcNow.ToString("O");
        await distributedCache.SetStringAsync(probeKey, value, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
        }, cancellationToken);

        var roundTrip = await distributedCache.GetStringAsync(probeKey, cancellationToken);
        return string.Equals(roundTrip, value, StringComparison.Ordinal)
            ? HealthCheckResult.Healthy("Redis cache round-trip succeeded.")
            : HealthCheckResult.Unhealthy("Redis cache round-trip failed.");
    }
}
