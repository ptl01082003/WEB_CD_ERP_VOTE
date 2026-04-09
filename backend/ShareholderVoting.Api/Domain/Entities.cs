namespace ShareholderVoting.Api.Domain;

public abstract class AuditableEntity
{
    public long Id { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public long? CreatedByUserId { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public long? UpdatedByUserId { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class Meeting : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime ScheduledAtUtc { get; set; }
    public string Timezone { get; set; } = "Asia/Bangkok";
    public MeetingStatus Status { get; set; } = MeetingStatus.Draft;
    public DateTime? CheckinOpenAtUtc { get; set; }
    public DateTime? CheckinCloseAtUtc { get; set; }
    public DateTime? VotingOpenAtUtc { get; set; }
    public DateTime? VotingCloseAtUtc { get; set; }
    public DateTime? SnapshotFrozenAtUtc { get; set; }
    public long? SnapshotImportBatchId { get; set; }
    public decimal TotalEligibleShares { get; set; }
    public int TotalEligibleShareholders { get; set; }
    public string? MetadataJson { get; set; }

    public List<ImportBatch> ImportBatches { get; set; } = [];
    public List<ShareholderSnapshot> ShareholderSnapshots { get; set; } = [];
    public List<Ticket> Tickets { get; set; } = [];
    public List<CheckIn> CheckIns { get; set; } = [];
    public List<Resolution> Resolutions { get; set; } = [];
    public List<QuorumSnapshot> QuorumSnapshots { get; set; } = [];
    public List<ProxyAuthorization> ProxyAuthorizations { get; set; } = [];
}

public sealed class User : AuditableEntity
{
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAtUtc { get; set; }
}

public sealed class ImportBatch : AuditableEntity
{
    public long MeetingId { get; set; }
    public Meeting? Meeting { get; set; }
    public string SourceType { get; set; } = "MANUAL_JSON";
    public string SourceFileName { get; set; } = string.Empty;
    public string SourceChecksum { get; set; } = string.Empty;
    public DateTime ImportedAtUtc { get; set; } = DateTime.UtcNow;
    public long? ImportedBy { get; set; }
    public ImportBatchStatus Status { get; set; } = ImportBatchStatus.Pending;
    public int TotalRows { get; set; }
    public int ValidRows { get; set; }
    public int InvalidRows { get; set; }
    public string? RawStoragePath { get; set; }
    public string? ErrorSummary { get; set; }

    public List<ImportBatchRow> Rows { get; set; } = [];
}

public sealed class ImportBatchRow : AuditableEntity
{
    public long ImportBatchId { get; set; }
    public ImportBatch? ImportBatch { get; set; }
    public string ShareholderCode { get; set; } = string.Empty;
    public string ShareholderName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public decimal ShareQuantity { get; set; }
    public decimal VotingWeight { get; set; }
    public bool AttendanceEligible { get; set; } = true;
    public bool VotingEligible { get; set; } = true;
    public string? RepresentativeName { get; set; }
    public string? RepresentativeDocumentNo { get; set; }
    public bool IsValid { get; set; } = true;
    public string? ValidationErrors { get; set; }
}

public sealed class ShareholderSnapshot : AuditableEntity
{
    public long MeetingId { get; set; }
    public Meeting? Meeting { get; set; }
    public long ImportBatchId { get; set; }
    public ImportBatch? ImportBatch { get; set; }
    public string SnapshotCode { get; set; } = string.Empty;
    public string ShareholderCode { get; set; } = string.Empty;
    public string ShareholderName { get; set; } = string.Empty;
    public string? NationalIdMasked { get; set; }
    public string? Email { get; set; }
    public string? PhoneMasked { get; set; }
    public string? Address { get; set; }
    public decimal ShareQuantity { get; set; }
    public decimal VotingWeight { get; set; }
    public bool AttendanceEligible { get; set; } = true;
    public bool VotingEligible { get; set; } = true;
    public string? RepresentativeName { get; set; }
    public string? RepresentativeDocumentNo { get; set; }
    public DateTime FrozenAtUtc { get; set; } = DateTime.UtcNow;

    public List<Ticket> Tickets { get; set; } = [];
    public List<CheckIn> CheckIns { get; set; } = [];
    public List<ProxyAuthorization> ProxyAuthorizations { get; set; } = [];
}

public sealed class Ticket : AuditableEntity
{
    public long MeetingId { get; set; }
    public Meeting? Meeting { get; set; }
    public long SnapshotId { get; set; }
    public ShareholderSnapshot? Snapshot { get; set; }
    public string Sid { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public int TokenVersion { get; set; } = 1;
    public TicketTokenType TokenType { get; set; } = TicketTokenType.CheckinPortal;
    public TicketStatus Status { get; set; } = TicketStatus.New;
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public long? RevokedBy { get; set; }
    public string? RevokedReason { get; set; }
    public DateTime? LastAccessAtUtc { get; set; }
    public string? LastAccessIpHash { get; set; }
    public string? LastAccessUserAgentHash { get; set; }
    public DateTime? CheckinAtUtc { get; set; }
    public DateTime? ApprovedForVoteAtUtc { get; set; }
    public DateTime? LastVoteAtUtc { get; set; }
    public DateTime? ConsumedAtUtc { get; set; }
}

public sealed class CheckIn : AuditableEntity
{
    public long MeetingId { get; set; }
    public Meeting? Meeting { get; set; }
    public long SnapshotId { get; set; }
    public ShareholderSnapshot? Snapshot { get; set; }
    public long TicketId { get; set; }
    public Ticket? Ticket { get; set; }
    public DateTime CheckinTimeUtc { get; set; } = DateTime.UtcNow;
    public string CheckinMethod { get; set; } = "ADMIN_SCANNER";
    public long? ScannerUserId { get; set; }
    public string? ScannerDeviceId { get; set; }
    public string? ClientIpHash { get; set; }
    public string? UserAgentHash { get; set; }
    public string? IdempotencyKey { get; set; }
    public string ResultCode { get; set; } = "SUCCESS";
}

public sealed class Resolution : AuditableEntity
{
    public long MeetingId { get; set; }
    public Meeting? Meeting { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public ResolutionStatus Status { get; set; } = ResolutionStatus.Draft;
    public VoteType VoteType { get; set; } = VoteType.SingleChoice;
    public int? MinSelections { get; set; }
    public int? MaxSelections { get; set; }
    public decimal? ThresholdPercent { get; set; }
    public DenominatorRule DenominatorRule { get; set; } = DenominatorRule.PresentShares;
    public bool AllowRevote { get; set; }
    public DateTime? OpenedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
    public DateTime? FinalizedAtUtc { get; set; }

    public List<ResolutionOption> Options { get; set; } = [];
}

public sealed class ResolutionOption : AuditableEntity
{
    public long ResolutionId { get; set; }
    public Resolution? Resolution { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public bool CountsAsAbstain { get; set; }
    public bool CountsAsAgainst { get; set; }
}

public sealed class Vote : AuditableEntity
{
    public long MeetingId { get; set; }
    public long ResolutionId { get; set; }
    public long SnapshotId { get; set; }
    public long TicketId { get; set; }
    public int VoteRound { get; set; } = 1;
    public decimal Weight { get; set; }
    public string Status { get; set; } = "VALID";
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public string? SubmittedIpHash { get; set; }
    public string? SubmittedUserAgentHash { get; set; }
    public string? IdempotencyKey { get; set; }
    public long? SubmittedByUserId { get; set; }

    public List<VoteSelection> Selections { get; set; } = [];
}

public sealed class VoteSelection : AuditableEntity
{
    public long VoteId { get; set; }
    public Vote? Vote { get; set; }
    public long ResolutionOptionId { get; set; }
    public ResolutionOption? ResolutionOption { get; set; }
    public decimal SelectedWeight { get; set; }
}

public sealed class VoteAggregate : AuditableEntity
{
    public long MeetingId { get; set; }
    public long ResolutionId { get; set; }
    public long ResolutionOptionId { get; set; }
    public int VoteCount { get; set; }
    public decimal AggregatedWeight { get; set; }
    public DateTime LastUpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public long Version { get; set; }
}

public sealed class QuorumSnapshot : AuditableEntity
{
    public long MeetingId { get; set; }
    public Meeting? Meeting { get; set; }
    public DateTime CapturedAtUtc { get; set; } = DateTime.UtcNow;
    public string Reason { get; set; } = "CHECKIN_SUCCESS";
    public int PresentShareholders { get; set; }
    public decimal PresentShares { get; set; }
    public int EligibleShareholders { get; set; }
    public decimal EligibleShares { get; set; }
    public decimal QuorumPercentByShareholders { get; set; }
    public decimal QuorumPercentByShares { get; set; }
}

public sealed class AuditLog
{
    public long Id { get; set; }
    public long? MeetingId { get; set; }
    public long? UserId { get; set; }
    public long? SnapshotId { get; set; }
    public long? TicketId { get; set; }
    public long? ResolutionId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public AuditAction Action { get; set; }
    public string Result { get; set; } = "SUCCESS";
    public string CorrelationId { get; set; } = string.Empty;
    public string? IdempotencyKey { get; set; }
    public string? ClientIpHash { get; set; }
    public string? UserAgentHash { get; set; }
    public string DetailsJson { get; set; } = "{}";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class NotificationLog : AuditableEntity
{
    public long MeetingId { get; set; }
    public long SnapshotId { get; set; }
    public long TicketId { get; set; }
    public string Channel { get; set; } = "EMAIL";
    public string RecipientMasked { get; set; } = string.Empty;
    public string TemplateCode { get; set; } = string.Empty;
    public string Status { get; set; } = "PENDING";
    public string? ProviderMessageId { get; set; }
    public DateTime? SentAtUtc { get; set; }
    public string? FailureReason { get; set; }
}

public sealed class ProxyAuthorization : AuditableEntity
{
    public long MeetingId { get; set; }
    public Meeting? Meeting { get; set; }
    public long GrantorSnapshotId { get; set; }
    public ShareholderSnapshot? GrantorSnapshot { get; set; }
    public string DelegateName { get; set; } = string.Empty;
    public string? DelegateNationalIdMasked { get; set; }
    public string? DelegateEmail { get; set; }
    public string? DelegatePhoneMasked { get; set; }
    public ProxyScope Scope { get; set; } = ProxyScope.AttendanceAndVote;
    public ProxyAuthorizationStatus Status { get; set; } = ProxyAuthorizationStatus.Active;
    public DateTime EffectiveFromUtc { get; set; } = DateTime.UtcNow;
    public DateTime? EffectiveToUtc { get; set; }
    public DateTime ApprovedAtUtc { get; set; } = DateTime.UtcNow;
    public long? ApprovedByUserId { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public long? RevokedByUserId { get; set; }
    public string? RevokedReason { get; set; }
    public string? Notes { get; set; }
}
