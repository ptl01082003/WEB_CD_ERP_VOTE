namespace ShareholderVoting.Api.Contracts;

public sealed record MetricDto(string Label, string Value, string Note);

public sealed record ShareholderDto(
    string Id,
    string Code,
    string FullName,
    string TaxCode,
    int Shares,
    decimal VotingPercent,
    string ProxyStatus,
    string Status,
    string AccessTicket,
    string AccessLink);

public sealed record ResolutionDto(
    string Id,
    string Code,
    string Title,
    string Category,
    string Description,
    decimal ApprovalThreshold,
    string VoteType,
    IReadOnlyList<string> Options);

public sealed record ShareholderQrDto(
    string ShareholderCode,
    string MeetingCode,
    string TaxCode,
    string QrPayload,
    string AccessToken,
    string ExpiresAt);

public sealed record AuditLogDto(
    string At,
    string Action,
    string Actor,
    string Note,
    string TraceId);

public sealed record TimelineDto(
    string At,
    string Title,
    string Description);

public sealed record MeetingOverviewDto(
    string MeetingCode,
    string Title,
    string MeetingDate,
    string Location,
    string Status);

public sealed record ImportStatusDto(
    string Source,
    string SnapshotFile,
    string ImportedAt,
    int ImportedRows,
    int InvalidRows,
    string Note);

public sealed record NotificationStatusDto(
    string Channel,
    int SentCount,
    int PendingCount,
    string LastSentAt,
    string Note);

public sealed record ReportExportDto(
    string Name,
    string Format,
    string Status,
    string Note);

public sealed record DashboardDto(
    MeetingOverviewDto Meeting,
    IReadOnlyList<MetricDto> Metrics,
    ImportStatusDto ImportStatus,
    IReadOnlyList<NotificationStatusDto> Notifications,
    IReadOnlyList<ReportExportDto> Reports,
    IReadOnlyList<ShareholderDto> Shareholders,
    IReadOnlyList<ResolutionDto> Resolutions,
    ShareholderQrDto ShareholderQr,
    IReadOnlyList<AuditLogDto> AuditLogs,
    IReadOnlyList<TimelineDto> Timeline);

public sealed record ShareholderAccessDto(
    string MeetingCode,
    string MeetingTitle,
    string Ticket,
    string MeetingToken,
    string ShareholderCode,
    string ShareholderName,
    string TaxCode,
    int Shares,
    decimal VotingPercent,
    bool IsCheckedIn,
    bool IsApproved,
    bool CanVote,
    string AccessState,
    string Note,
    IReadOnlyList<ResolutionDto> Resolutions);

public sealed record AdminLoginCommand(string Username, string Password);

public sealed record AdminLoginResponse(string AdminToken, string DisplayName, string RoleCode);

public sealed record AdminUserDto(
    Guid AdminUserId,
    string Username,
    string DisplayName,
    string RoleCode,
    bool IsActive);

public sealed record UpsertAdminUserCommand(
    string Username,
    string DisplayName,
    string Password,
    string RoleCode,
    bool IsActive);

public sealed record ApproveShareholderAccessCommand(
    string MeetingCode,
    string Ticket,
    string MeetingToken);

public sealed record ShareholderVoteCommand(
    string Ticket,
    string MeetingCode,
    string MeetingToken,
    string ResolutionId,
    IReadOnlyList<string> SelectedOptions);
