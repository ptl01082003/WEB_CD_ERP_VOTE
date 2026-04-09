using System.ComponentModel.DataAnnotations;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Contracts;

public sealed class GenerateTicketsRequest
{
    public DateTime? ExpiresAtUtc { get; set; }

    [StringLength(500)]
    public string? PortalBaseUrl { get; set; }

    public bool IncludeRawTokensInResponse { get; set; } = true;
}

public sealed record TicketPreviewDto(
    long TicketId,
    string Sid,
    string ShareholderCode,
    string ShareholderName,
    DateTime ExpiresAtUtc,
    string CheckinUrl,
    string? RawToken);

public sealed record GenerateTicketsResponse(
    long MeetingId,
    int GeneratedCount,
    List<TicketPreviewDto> Tickets);

public sealed class RevokeTicketRequest
{
    [Required, StringLength(255)]
    public string Reason { get; set; } = string.Empty;
}

public sealed record PortalMeetingDto(long Id, string Code, string Name, DateTime ScheduledAtUtc, MeetingStatus Status);

public sealed record PortalTicketDto(
    long Id,
    TicketStatus Status,
    bool IsCheckedIn,
    bool CanVote,
    DateTime ExpiresAtUtc,
    DateTime? CheckedInAtUtc);

public sealed record PortalShareholderDto(
    long SnapshotId,
    string ShareholderCode,
    string ShareholderName,
    decimal Shares,
    decimal VotingWeight);

public sealed record PortalAccessResponse(
    PortalMeetingDto Meeting,
    PortalTicketDto Ticket,
    PortalShareholderDto Shareholder,
    int OpenResolutionCount,
    ProxyUsageDto? Proxy);
