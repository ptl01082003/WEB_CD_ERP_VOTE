using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using ShareholderVoting.Api.Models;

namespace ShareholderVoting.Api.Services;

// Bootstrapper nay tu dong tao bang workflow khi API khoi dong.
// Muc tieu la de anh chi can doi connection string la he thong co the tao schema va bang can thiet.
public sealed class DatabaseBootstrapper : IHostedService
{
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly DataSourceOptions _options;

    public DatabaseBootstrapper(
        IConfiguration configuration,
        IWebHostEnvironment environment,
        IOptions<DataSourceOptions> options)
    {
        _configuration = configuration;
        _environment = environment;
        _options = options.Value;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var connectionString = _configuration.GetConnectionString("VotingDb");
        if (string.IsNullOrWhiteSpace(connectionString) || !_options.AutoCreateWorkflowTables)
        {
            return;
        }

        var root = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "..", "..", ".."));
        var schemaPath = Path.Combine(root, "db", "schema.sql");
        var cleanSeedPath = Path.Combine(root, "db", "seed-clean.sql");
        var seedPath = File.Exists(cleanSeedPath)
            ? cleanSeedPath
            : Path.Combine(root, "db", "seed.sql");

        if (File.Exists(schemaPath) && !await WorkflowSchemaExistsAsync(connectionString, cancellationToken))
        {
            await ExecuteSqlScriptAsync(connectionString, await File.ReadAllTextAsync(schemaPath, cancellationToken), cancellationToken);
        }

        if (_options.AutoSeedWorkflowTables && File.Exists(seedPath))
        {
            await ExecuteSqlScriptAsync(connectionString, await File.ReadAllTextAsync(seedPath, cancellationToken), cancellationToken);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    private static async Task<bool> WorkflowSchemaExistsAsync(string connectionString, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        const string sql = """
            SELECT CASE WHEN OBJECT_ID('voting.AdminUsers', 'U') IS NULL THEN 0 ELSE 1 END;
            """;

        await using var command = new SqlCommand(sql, connection);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result) == 1;
    }

    private static async Task ExecuteSqlScriptAsync(string connectionString, string script, CancellationToken cancellationToken)
    {
        var batches = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
            .Where(batch => !string.IsNullOrWhiteSpace(batch))
            .ToList();

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        foreach (var batch in batches)
        {
            await using var command = new SqlCommand(batch, connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }
}
