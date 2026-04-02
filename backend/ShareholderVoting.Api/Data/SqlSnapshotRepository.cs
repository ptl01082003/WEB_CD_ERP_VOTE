using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using ShareholderVoting.Api.Models;

namespace ShareholderVoting.Api.Data;

// Repository nay doc du lieu co dong / nghi quyet tu SQL Server that.
// Neu DB thuc te cua anh khac schema mau, chi can sua query trong appsettings.
public sealed class SqlSnapshotRepository : ISnapshotRepository
{
    private readonly string _connectionString;
    private readonly DataSourceOptions _options;

    public SqlSnapshotRepository(IConfiguration configuration, IOptions<DataSourceOptions> options)
    {
        _connectionString = configuration.GetConnectionString("VotingDb") ?? string.Empty;
        _options = options.Value;
    }

    public IReadOnlyList<Shareholder> GetShareholders(string meetingCode)
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            return SeedData.Shareholders();
        }

        using var connection = new SqlConnection(_connectionString);
        var rows = connection.Query<ShareholderRow>(_options.ShareholderQuery, new { MeetingCode = meetingCode }).ToList();

        return rows.Select(row => new Shareholder
        {
            Id = row.Id.ToString(),
            Code = row.Code,
            FullName = row.FullName,
            TaxCode = row.TaxCode,
            Shares = row.Shares,
            VotingPercent = row.VotingPercent,
            ProxyStatus = row.ProxyStatus,
            Status = row.Status
        }).ToList();
    }

    public IReadOnlyList<Resolution> GetResolutions(string meetingCode)
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            return SeedData.Resolutions();
        }

        using var connection = new SqlConnection(_connectionString);
        var resolutions = connection.Query<ResolutionRow>(_options.ResolutionQuery, new { MeetingCode = meetingCode }).ToList();
        var options = connection.Query<ResolutionOptionRow>(_options.ResolutionOptionQuery, new { MeetingCode = meetingCode }).ToList();

        return resolutions.Select(row => new Resolution
        {
            Id = row.Id.ToString(),
            Code = row.Code,
            Title = row.Title,
            Category = row.Category,
            Description = row.Description,
            ApprovalThreshold = row.ApprovalThreshold,
            VoteType = row.VoteType,
            Options = options.Where(item => item.ResolutionId == row.Id).Select(item => item.Label).ToList()
        }).ToList();
    }

    private sealed class ShareholderRow
    {
        public Guid Id { get; init; }
        public string Code { get; init; } = string.Empty;
        public string FullName { get; init; } = string.Empty;
        public string TaxCode { get; init; } = string.Empty;
        public int Shares { get; init; }
        public decimal VotingPercent { get; init; }
        public string ProxyStatus { get; init; } = string.Empty;
        public string Status { get; init; } = string.Empty;
    }

    private sealed class ResolutionRow
    {
        public Guid Id { get; init; }
        public string Code { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string Category { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public decimal ApprovalThreshold { get; init; }
        public string VoteType { get; init; } = string.Empty;
    }

    private sealed class ResolutionOptionRow
    {
        public Guid ResolutionId { get; init; }
        public string Label { get; init; } = string.Empty;
    }
}
