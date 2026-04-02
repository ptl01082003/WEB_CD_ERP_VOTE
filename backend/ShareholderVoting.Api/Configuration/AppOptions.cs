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
