namespace ShareholderVoting.Api.Configuration;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "ShareholderVoting.Api";
    public string Audience { get; set; } = "ShareholderVoting.Admin";
    public string SigningKey { get; set; } = string.Empty;
    public int ExpiresMinutes { get; set; } = 480;
}

public sealed class TicketTokenOptions
{
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "agm.company.com";
    public int DefaultHoursToExpire { get; set; } = 24;
    public string TokenType { get; set; } = "CHECKIN_PORTAL";
}

public sealed class RedisOptions
{
    public bool Enabled { get; set; }
    public string ConnectionString { get; set; } = "localhost:6379";
    public string InstanceName { get; set; } = "agm-voting:";
}

public sealed class CorsOptions
{
    public List<string> AllowedOrigins { get; set; } = [];
}

public sealed class SeedAdminOptions
{
    public string Username { get; set; } = "admin";
    public string Password { get; set; } = "Admin@123456";
    public string DisplayName { get; set; } = "System Admin";
    public string Role { get; set; } = "SuperAdmin";
}

public sealed class PlatformOptions
{
    public string BaseCheckinUrl { get; set; } = "http://localhost:5238/ci";
}

public sealed class RateLimitOptions
{
    public int PermitLimit { get; set; } = 20;
    public int WindowSeconds { get; set; } = 60;
}

public sealed class NotificationOptions
{
    public bool EmailEnabled { get; set; }
    public bool SmsEnabled { get; set; }
    public string SenderName { get; set; } = "AGM Voting";
    public string SenderEmail { get; set; } = string.Empty;
}

public sealed class SmtpOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool EnableSsl { get; set; } = true;
}

public sealed class SmsOptions
{
    public string Endpoint { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string Sender { get; set; } = "AGM";
}

public sealed class SampleDataOptions
{
    public bool Enabled { get; set; }
    public string MeetingCode { get; set; } = "DHCD-SAMPLE-2026";
    public string MeetingName { get; set; } = "Dai hoi co dong mau";
    public string PortalBaseUrl { get; set; } = "http://localhost:5238/ci";
}

public sealed class RealtimeOptions
{
    public bool UseRedisBackplane { get; set; }
    public bool RequireStickySessions { get; set; }
    public string ScaleOutMode { get; set; } = "SingleNode";
    public string Notes { get; set; } = "Use Redis backplane when running multiple API instances behind a load balancer.";
}
