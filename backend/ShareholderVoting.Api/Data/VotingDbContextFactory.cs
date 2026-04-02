using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ShareholderVoting.Api.Data;

public sealed class VotingDbContextFactory : IDesignTimeDbContextFactory<VotingDbContext>
{
    public VotingDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var optionsBuilder = new DbContextOptionsBuilder<VotingDbContext>();
        optionsBuilder.UseSqlServer(configuration.GetConnectionString("VotingDb"));

        return new VotingDbContext(optionsBuilder.Options);
    }
}
