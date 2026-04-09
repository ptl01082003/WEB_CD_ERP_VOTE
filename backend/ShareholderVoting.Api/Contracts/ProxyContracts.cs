using System.ComponentModel.DataAnnotations;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Contracts;

public sealed class CreateProxyAuthorizationRequest
{
    [Required]
    public long GrantorSnapshotId { get; set; }

    [Required, StringLength(255)]
    public string DelegateName { get; set; } = string.Empty;

    [StringLength(100)]
    public string? DelegateNationalIdMasked { get; set; }

    [EmailAddress]
    public string? DelegateEmail { get; set; }

    [StringLength(50)]
    public string? DelegatePhoneMasked { get; set; }

    [Required]
    public ProxyScope Scope { get; set; } = ProxyScope.AttendanceAndVote;

    public DateTime? EffectiveFromUtc { get; set; }
    public DateTime? EffectiveToUtc { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }
}

public sealed class RevokeProxyAuthorizationRequest
{
    [Required, StringLength(255)]
    public string Reason { get; set; } = string.Empty;
}

public sealed record ProxyAuthorizationResponse(
    long Id,
    long MeetingId,
    long GrantorSnapshotId,
    string GrantorShareholderCode,
    string GrantorShareholderName,
    string DelegateName,
    string? DelegateNationalIdMasked,
    string? DelegateEmail,
    string? DelegatePhoneMasked,
    ProxyScope Scope,
    ProxyAuthorizationStatus Status,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    DateTime ApprovedAtUtc,
    string? Notes,
    DateTime? RevokedAtUtc,
    string? RevokedReason);

public sealed record ShareholderProxySummaryDto(
    long SnapshotId,
    string ShareholderCode,
    string ShareholderName,
    decimal VotingWeight,
    bool AttendanceEligible,
    bool VotingEligible,
    bool HasActiveProxy);

public sealed record ProxyUsageDto(
    long ProxyAuthorizationId,
    string DelegateName,
    ProxyScope Scope,
    ProxyAuthorizationStatus Status,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc);
