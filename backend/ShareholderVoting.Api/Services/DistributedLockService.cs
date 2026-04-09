using StackExchange.Redis;

namespace ShareholderVoting.Api.Services;

public sealed class DistributedLockService(IConnectionMultiplexer? connectionMultiplexer)
{
    private const string ReleaseScript = """
        if redis.call('get', KEYS[1]) == ARGV[1] then
            return redis.call('del', KEYS[1])
        end
        return 0
        """;

    public async Task<IAsyncDisposable?> TryAcquireAsync(string key, TimeSpan ttl, CancellationToken cancellationToken)
    {
        if (connectionMultiplexer is null)
        {
            return null;
        }

        var database = connectionMultiplexer.GetDatabase();
        var owner = Guid.NewGuid().ToString("N");
        var acquired = await database.StringSetAsync(key, owner, ttl, When.NotExists);
        if (!acquired)
        {
            return null;
        }

        return new RedisLease(database, key, owner);
    }

    private sealed class RedisLease(IDatabaseAsync database, string key, string owner) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await database.ScriptEvaluateAsync(ReleaseScript, [new RedisKey(key)], [new RedisValue(owner)]);
        }
    }
}
