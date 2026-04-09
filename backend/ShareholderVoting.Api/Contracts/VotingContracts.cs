using System.ComponentModel.DataAnnotations;

namespace ShareholderVoting.Api.Contracts;

public sealed class CastVoteRequest
{
    [Required]
    public string Token { get; set; } = string.Empty;

    [Required]
    public long ResolutionId { get; set; }

    [Required, MinLength(1)]
    public List<long> OptionIds { get; set; } = [];

    [StringLength(100)]
    public string? IdempotencyKey { get; set; }
}

public sealed record VoteReceiptResponse(
    string Code,
    long MeetingId,
    string MeetingCode,
    long ResolutionId,
    string ResolutionCode,
    long SnapshotId,
    string ShareholderCode,
    decimal Weight,
    int VoteRound,
    DateTime SubmittedAtUtc,
    IReadOnlyCollection<long> OptionIds,
    ResolutionResultResponse Aggregate,
    ProxyUsageDto? Proxy);
