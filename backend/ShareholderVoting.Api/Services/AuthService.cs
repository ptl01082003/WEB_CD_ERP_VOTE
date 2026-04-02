using Microsoft.EntityFrameworkCore;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Data;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Services;

public sealed class AuthService(
    VotingDbContext dbContext,
    PasswordHashService passwordHashService,
    JwtTokenService jwtTokenService,
    AuditService auditService)
{
    public async Task<AdminLoginResponse> LoginAsync(AdminLoginRequest request, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.SingleOrDefaultAsync(x => x.Username == request.Username, cancellationToken);
        if (user is null || !user.IsActive || !passwordHashService.VerifyPassword(request.Password, user.PasswordHash))
        {
            throw new AppException("AUTH_INVALID_CREDENTIALS", "Invalid username or password.", StatusCodes.Status401Unauthorized);
        }

        user.LastLoginAtUtc = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        var (token, expiresInSeconds) = jwtTokenService.CreateAdminToken(user);

        await auditService.WriteAsync(
            AuditAction.AdminLogin,
            entityType: nameof(User),
            entityId: user.Id.ToString(),
            result: "SUCCESS",
            meetingId: null,
            metadata: metadata,
            details: new { user.Username, user.Role },
            cancellationToken: cancellationToken);

        return new AdminLoginResponse(
            token,
            expiresInSeconds,
            new AdminUserDto(user.Id, user.Username, user.DisplayName, user.Role));
    }
}
