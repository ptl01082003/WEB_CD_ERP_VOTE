using System.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using ShareholderVoting.Api.Data;
using ShareholderVoting.Api.Domain;
using ShareholderVoting.Api.Services;
using Xunit;

namespace ShareholderVoting.Api.IntegrationTests;

public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _databaseName = $"agm-tests-{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(DbContextOptions<VotingDbContext>));
            services.RemoveAll(typeof(VotingDbContext));
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<VotingDbContext>));
            services.RemoveAll<IHostedService>();

            services.AddDbContext<VotingDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName)
                    .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        });
    }

    public async Task InitializeAsync()
    {
        _ = CreateClient();

        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<VotingDbContext>();
        var passwordHashService = scope.ServiceProvider.GetRequiredService<PasswordHashService>();

        if (await dbContext.Users.AnyAsync(x => x.Username == "admin"))
        {
            return;
        }

        dbContext.Users.Add(new User
        {
            Username = "admin",
            PasswordHash = passwordHashService.HashPassword("Admin@123456"),
            DisplayName = "Integration Admin",
            Role = UserRole.SuperAdmin,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync();
    }

    Task IAsyncLifetime.DisposeAsync()
    {
        Dispose();
        return Task.CompletedTask;
    }
}
