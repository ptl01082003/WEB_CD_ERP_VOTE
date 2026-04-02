namespace ShareholderVoting.Api.Models;

public sealed class AdminOptions
{
    public string Username { get; init; } = "admin";
    public string Password { get; init; } = "123456";
    public string DisplayName { get; init; } = "Ban to chuc";
}

public sealed class DataSourceOptions
{
    public bool UseSqlRepository { get; init; }
    public bool AutoCreateWorkflowTables { get; init; } = true;
    public bool AutoSeedWorkflowTables { get; init; } = true;
    public string MeetingCode { get; init; } = "DHCD-2026";
    public string BaseShareholderUrl { get; init; } = "http://localhost:5173";
    public string ShareholderQuery { get; init; } = """
        SELECT
            s.SnapshotId AS Id,
            s.ShareholderCode AS Code,
            s.FullName,
            s.TaxCode,
            s.Shares,
            s.VotingPercent,
            s.ProxyStatus,
            CASE
                WHEN s.IsEligible = 0 THEN N'Khong hop le'
                WHEN vs.SessionId IS NOT NULL THEN N'Da mo quyen vote'
                WHEN t.UsedAt IS NOT NULL THEN N'Da check-in'
                ELSE N'Chua xac thuc'
            END AS Status
        FROM voting.ShareholderSnapshots s
        OUTER APPLY
        (
            SELECT TOP 1 UsedAt
            FROM voting.CheckInTickets
            WHERE MeetingId = s.MeetingId
              AND ShareholderCode = s.ShareholderCode
              AND IsRevoked = 0
            ORDER BY CreatedAt DESC
        ) t
        OUTER APPLY
        (
            SELECT TOP 1 SessionId
            FROM voting.VoteSessions
            WHERE MeetingId = s.MeetingId
              AND ShareholderCode = s.ShareholderCode
              AND RevokedAt IS NULL
            ORDER BY IssuedAt DESC
        ) vs
        WHERE s.MeetingId = (SELECT TOP 1 MeetingId FROM voting.Meetings WHERE MeetingCode = @MeetingCode)
        ORDER BY s.ShareholderCode;
        """;
    public string ResolutionQuery { get; init; } = """
        SELECT
            ResolutionId AS Id,
            ResolutionCode AS Code,
            Title,
            Category,
            Description,
            ApprovalThreshold,
            VoteType
        FROM voting.Resolutions
        WHERE MeetingId = (SELECT TOP 1 MeetingId FROM voting.Meetings WHERE MeetingCode = @MeetingCode)
        ORDER BY SortOrder;
        """;
    public string ResolutionOptionQuery { get; init; } = """
        SELECT
            ResolutionId,
            Label
        FROM voting.ResolutionOptions
        WHERE ResolutionId IN (
            SELECT ResolutionId
            FROM voting.Resolutions
            WHERE MeetingId = (SELECT TOP 1 MeetingId FROM voting.Meetings WHERE MeetingCode = @MeetingCode)
        )
        ORDER BY SortOrder;
        """;
}
