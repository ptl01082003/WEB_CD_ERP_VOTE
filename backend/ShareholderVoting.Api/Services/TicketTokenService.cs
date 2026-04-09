using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Configuration;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Services;

public sealed class TicketTokenService(IOptions<TicketTokenOptions> options)
{
    private readonly TicketTokenOptions _options = options.Value;

    public GeneratedTicketToken Generate(long meetingId, string meetingCode, Ticket ticket)
    {
        var payload = new TicketTokenPayload(
            Sid: ticket.Sid,
            MeetingId: meetingId,
            MeetingCode: meetingCode,
            Type: ticket.TokenType.ToString().ToUpperInvariant(),
            ExpUnix: new DateTimeOffset(DateTime.SpecifyKind(ticket.ExpiresAtUtc, DateTimeKind.Utc)).ToUnixTimeSeconds(),
            Jti: $"v{ticket.TokenVersion}");

        var payloadJson = JsonSerializer.Serialize(payload);
        var payloadBytes = Encoding.UTF8.GetBytes(payloadJson);
        var payloadEncoded = SecurityHelpers.Base64UrlEncode(payloadBytes);

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_options.SecretKey));
        var signatureBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(payloadEncoded));
        var signatureEncoded = SecurityHelpers.Base64UrlEncode(signatureBytes);

        var rawToken = $"{payloadEncoded}.{signatureEncoded}";
        var tokenHash = SecurityHelpers.Sha256(rawToken);

        return new GeneratedTicketToken(rawToken, tokenHash, payload);
    }

    public TicketTokenValidationResult Validate(string rawToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return TicketTokenValidationResult.Invalid("TOKEN_INVALID", "Token is required.");
        }

        var parts = rawToken.Split('.', 2, StringSplitOptions.TrimEntries);
        if (parts.Length != 2)
        {
            return TicketTokenValidationResult.Invalid("TOKEN_INVALID", "Token format is invalid.");
        }

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_options.SecretKey));
        var expectedSignature = SecurityHelpers.Base64UrlEncode(hmac.ComputeHash(Encoding.UTF8.GetBytes(parts[0])));
        if (!SecurityHelpers.SlowEquals(expectedSignature, parts[1]))
        {
            return TicketTokenValidationResult.Invalid("TOKEN_INVALID", "Token signature is invalid.");
        }

        TicketTokenPayload? payload;
        try
        {
            var payloadJson = Encoding.UTF8.GetString(SecurityHelpers.Base64UrlDecode(parts[0]));
            payload = JsonSerializer.Deserialize<TicketTokenPayload>(payloadJson);
        }
        catch
        {
            return TicketTokenValidationResult.Invalid("TOKEN_INVALID", "Token payload is invalid.");
        }

        if (payload is null || string.IsNullOrWhiteSpace(payload.Sid))
        {
            return TicketTokenValidationResult.Invalid("TOKEN_INVALID", "Token payload is missing sid.");
        }

        if (DateTimeOffset.FromUnixTimeSeconds(payload.ExpUnix).UtcDateTime <= DateTime.UtcNow)
        {
            return TicketTokenValidationResult.Invalid("TOKEN_EXPIRED", "Token has expired.");
        }

        return TicketTokenValidationResult.Valid(payload, SecurityHelpers.Sha256(rawToken));
    }
}

public sealed record GeneratedTicketToken(string RawToken, string TokenHash, TicketTokenPayload Payload);

public sealed record TicketTokenPayload(
    string Sid,
    long MeetingId,
    string MeetingCode,
    string Type,
    long ExpUnix,
    string Jti);

public sealed class TicketTokenValidationResult
{
    private TicketTokenValidationResult(bool isValid, TicketTokenPayload? payload, string tokenHash, string? errorCode, string? errorMessage)
    {
        IsValid = isValid;
        Payload = payload;
        TokenHash = tokenHash;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
    }

    public bool IsValid { get; }
    public TicketTokenPayload? Payload { get; }
    public string TokenHash { get; } = string.Empty;
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }

    public static TicketTokenValidationResult Invalid(string code, string message)
        => new(false, null, string.Empty, code, message);

    public static TicketTokenValidationResult Valid(TicketTokenPayload payload, string tokenHash)
        => new(true, payload, tokenHash, null, null);
}
