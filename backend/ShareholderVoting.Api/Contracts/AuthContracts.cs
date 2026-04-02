using System.ComponentModel.DataAnnotations;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Contracts;

public sealed class AdminLoginRequest
{
    [Required, StringLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Password { get; set; } = string.Empty;
}

public sealed record AdminUserDto(long Id, string Username, string DisplayName, UserRole Role);

public sealed record AdminLoginResponse(
    string AccessToken,
    int ExpiresInSeconds,
    AdminUserDto User);
