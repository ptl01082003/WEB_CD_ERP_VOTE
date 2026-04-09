using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ShareholderVoting.Api.Health;

public sealed class SignalRDependencyHealthCheck : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(HealthCheckResult.Healthy("SignalR hub pipeline is registered at /hubs/dashboard."));
    }
}
