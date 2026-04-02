namespace ShareholderVoting.Api.Models;

public sealed class Shareholder
{
    public string Id { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string TaxCode { get; init; } = string.Empty;
    public int Shares { get; init; }
    public decimal VotingPercent { get; init; }
    public string ProxyStatus { get; init; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public sealed class Resolution
{
    public string Id { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal ApprovalThreshold { get; init; }
    public string VoteType { get; init; } = string.Empty;
    public IReadOnlyList<string> Options { get; init; } = Array.Empty<string>();
}

public sealed class AuditLog
{
    public string At { get; init; } = string.Empty;
    public string Action { get; init; } = string.Empty;
    public string Actor { get; init; } = string.Empty;
    public string Note { get; init; } = string.Empty;
    public string TraceId { get; init; } = string.Empty;
}

public sealed class TimelineEntry
{
    public string At { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
}
