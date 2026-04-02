using System.ComponentModel.DataAnnotations;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Contracts;

public sealed class CreateMeetingRequest
{
    [Required, StringLength(50)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public DateTime ScheduledAtUtc { get; set; }
    [Required, StringLength(50)]
    public string Timezone { get; set; } = "Asia/Bangkok";
    public DateTime? CheckinOpenAtUtc { get; set; }
    public DateTime? CheckinCloseAtUtc { get; set; }
}

public sealed class UpdateMeetingStatusRequest
{
    [Required]
    public MeetingStatus Status { get; set; }
}

public sealed record MeetingResponse(
    long Id,
    string Code,
    string Name,
    string? Description,
    DateTime ScheduledAtUtc,
    string Timezone,
    MeetingStatus Status,
    DateTime? CheckinOpenAtUtc,
    DateTime? CheckinCloseAtUtc,
    DateTime? SnapshotFrozenAtUtc,
    decimal TotalEligibleShares,
    int TotalEligibleShareholders);

public sealed class ImportShareholdersRequest
{
    [Required]
    public string SourceFileName { get; set; } = "manual-import.json";

    [Required]
    public List<ImportShareholderRowRequest> Rows { get; set; } = [];
}

public sealed class ImportShareholderRowRequest
{
    [Required, StringLength(100)]
    public string ShareholderCode { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string ShareholderName { get; set; } = string.Empty;

    [EmailAddress]
    public string? Email { get; set; }

    [StringLength(50)]
    public string? Phone { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }

    [Range(typeof(decimal), "0", "999999999999999")]
    public decimal ShareQuantity { get; set; }

    [Range(typeof(decimal), "0", "999999999999999")]
    public decimal VotingWeight { get; set; }

    public bool AttendanceEligible { get; set; } = true;
    public bool VotingEligible { get; set; } = true;
    public string? RepresentativeName { get; set; }
    public string? RepresentativeDocumentNo { get; set; }
}

public sealed record ImportBatchResponse(
    long ImportBatchId,
    long MeetingId,
    ImportBatchStatus Status,
    int TotalRows,
    int ValidRows,
    int InvalidRows);

public sealed class FreezeSnapshotRequest
{
    [Required]
    public long ImportBatchId { get; set; }
}

public sealed record FreezeSnapshotResponse(
    long MeetingId,
    long ImportBatchId,
    DateTime SnapshotFrozenAtUtc,
    int TotalEligibleShareholders,
    decimal TotalEligibleShares);
