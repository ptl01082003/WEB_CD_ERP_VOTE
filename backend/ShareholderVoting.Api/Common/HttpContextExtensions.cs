using System.Security.Claims;

namespace ShareholderVoting.Api.Common;

public static class HttpContextExtensions
{
    public static RequestMetadata BuildRequestMetadata(this HttpContext httpContext)
    {
        long? userId = null;
        var userIdClaim = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (long.TryParse(userIdClaim, out var parsedUserId))
        {
            userId = parsedUserId;
        }

        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var userAgent = httpContext.Request.Headers.UserAgent.ToString();
        var correlationId = httpContext.TraceIdentifier;

        return new RequestMetadata(
            userId,
            SecurityHelpers.Sha256(ip),
            SecurityHelpers.Sha256(userAgent),
            correlationId);
    }
}

public sealed record RequestMetadata(
    long? UserId,
    string ClientIpHash,
    string UserAgentHash,
    string CorrelationId);
