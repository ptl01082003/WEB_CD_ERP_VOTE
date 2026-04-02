namespace ShareholderVoting.Api.Models;

public sealed class AdminUser
{
    public Guid AdminUserId { get; init; }
    public string Username { get; init; } = string.Empty;
    public string PasswordHash { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string RoleCode { get; init; } = string.Empty;
    public bool IsActive { get; init; }
}
