using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShareholderVoting.Api.Configuration;
using ShareholderVoting.Api.Domain;
using ShareholderVoting.Api.Services;

namespace ShareholderVoting.Api.Data;

public sealed class SeedDataHostedService(
    IServiceProvider serviceProvider,
    IOptions<SeedAdminOptions> seedAdminOptions,
    ILogger<SeedDataHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<VotingDbContext>();
        var passwordHashService = scope.ServiceProvider.GetRequiredService<PasswordHashService>();

        await dbContext.Database.MigrateAsync(cancellationToken);

        var seed = seedAdminOptions.Value;

        var admin = await dbContext.Users.FirstOrDefaultAsync(x => x.Username == seed.Username, cancellationToken);
        if (admin is not null)
        {
            return;
        }

        var role = Enum.TryParse<UserRole>(seed.Role, true, out var parsedRole)
            ? parsedRole
            : UserRole.SuperAdmin;

        dbContext.Users.Add(new User
        {
            Username = seed.Username,
            PasswordHash = passwordHashService.HashPassword(seed.Password),
            DisplayName = seed.DisplayName,
            Role = role,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded default admin user {Username}", seed.Username);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
