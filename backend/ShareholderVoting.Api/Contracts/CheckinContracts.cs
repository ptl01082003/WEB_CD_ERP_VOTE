using System.ComponentModel.DataAnnotations;

namespace ShareholderVoting.Api.Contracts;

public sealed class CheckinRequest
{
    [Required]
    public string Token { get; set; } = string.Empty;

    [StringLength(100)]
    public string? ScannerDeviceId { get; set; }

    [StringLength(100)]
    public string? IdempotencyKey { get; set; }
}

public sealed record QuorumDto(
    int PresentShareholders,
    int EligibleShareholders,
    decimal PresentShares,
    decimal EligibleShares,
    decimal QuorumPercentByShareholders,
    decimal QuorumPercentByShares);

public sealed record CheckinResponse(
    string Code,
    long MeetingId,
    string MeetingCode,
    string ShareholderCode,
    string ShareholderName,
    decimal Shares,
    DateTime CheckedInAtUtc,
    QuorumDto Quorum,
    ProxyUsageDto? Proxy);

public sealed record RecentCheckinDto(
    string ShareholderCode,
    string ShareholderName,
    decimal Shares,
    DateTime CheckedInAtUtc,
    string ResultCode);

public sealed record DashboardResponse(
    long MeetingId,
    string MeetingCode,
    string MeetingName,
    string Status,
    QuorumDto Quorum,
    IReadOnlyCollection<RecentCheckinDto> RecentCheckins);
