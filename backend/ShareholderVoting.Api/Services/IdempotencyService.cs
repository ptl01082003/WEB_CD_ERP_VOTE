using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using ShareholderVoting.Api.Contracts;

namespace ShareholderVoting.Api.Services;

public sealed class IdempotencyService(IDistributedCache cache)
{
    public async Task<VoteReceiptResponse?> GetVoteResponseAsync(string idempotencyKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return null;
        }

        var json = await cache.GetStringAsync($"vote:{idempotencyKey}", cancellationToken);
        return string.IsNullOrWhiteSpace(json)
            ? null
            : JsonSerializer.Deserialize<VoteReceiptResponse>(json);
    }

    public async Task<CheckinResponse?> GetCheckinResponseAsync(string idempotencyKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return null;
        }

        var json = await cache.GetStringAsync($"checkin:{idempotencyKey}", cancellationToken);
        return string.IsNullOrWhiteSpace(json)
            ? null
            : JsonSerializer.Deserialize<CheckinResponse>(json);
    }

    public Task StoreCheckinResponseAsync(string idempotencyKey, CheckinResponse response, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return Task.CompletedTask;
        }

        var json = JsonSerializer.Serialize(response);
        return cache.SetStringAsync(
            $"checkin:{idempotencyKey}",
            json,
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
            },
            cancellationToken);
    }

    public Task StoreVoteResponseAsync(string idempotencyKey, VoteReceiptResponse response, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return Task.CompletedTask;
        }

        var json = JsonSerializer.Serialize(response);
        return cache.SetStringAsync(
            $"vote:{idempotencyKey}",
            json,
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
            },
            cancellationToken);
    }
}
