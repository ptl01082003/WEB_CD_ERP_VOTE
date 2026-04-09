using System.Security.Cryptography;
using System.Text;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using ShareholderVoting.Api.Contracts.Legacy;
using ShareholderVoting.Api.Models;

namespace ShareholderVoting.Api.Data;

// Repository nay chiu trach nhiem phan workflow "song":
// - Dong bo snapshot co dong tu ERP (dmcodong + view quyen)
// - Sinh / dong bo QR ca nhan cho co dong
// - Ghi check-in, approve ticket, vote va audit vao SQL
// - Tong hop cac khoi dashboard de FE chi can goi 1 payload
public sealed class SqlVotingWorkflowRepository
{
    private readonly string _connectionString;
    private readonly DataSourceOptions _options;

    public SqlVotingWorkflowRepository(IConfiguration configuration, IOptions<DataSourceOptions> options)
    {
        _connectionString = configuration.GetConnectionString("VotingDb") ?? string.Empty;
        _options = options.Value;
    }

    public void EnsureWorkflowData(string meetingCode, string baseShareholderUrl)
    {
        using var connection = OpenConnection();
        var meeting = GetMeetingRow(connection, meetingCode);
        if (meeting is null)
        {
            return;
        }

        using var transaction = connection.BeginTransaction();
        ImportSnapshotFromErp(connection, transaction, meeting);
        EnsureSnapshotAudit(connection, transaction, meeting);
        EnsureTickets(connection, transaction, meeting, baseShareholderUrl);
        transaction.Commit();
    }

    public WorkflowDashboardData GetDashboardData(string meetingCode)
    {
        using var connection = OpenConnection();
        var meeting = GetMeetingRow(connection, meetingCode) ?? throw new InvalidOperationException("Khong tim thay ky hop.");

        var importRow = connection.QuerySingle<ImportStatusRow>(
            """
            SELECT
                COUNT(*) AS ImportedRows,
                SUM(CASE WHEN IsEligible = 1 THEN 0 ELSE 1 END) AS InvalidRows,
                MAX(ImportedAt) AS ImportedAt
            FROM voting.ShareholderSnapshots
            WHERE MeetingId = @MeetingId;
            """,
            new { meeting.MeetingId });

        var notificationRows = connection.Query<NotificationStatusRow>(
            """
            SELECT
                Channel,
                SUM(CASE WHEN DeliveryStatus = 'SENT' THEN 1 ELSE 0 END) AS SentCount,
                SUM(CASE WHEN DeliveryStatus <> 'SENT' THEN 1 ELSE 0 END) AS PendingCount,
                MAX(SentAt) AS LastSentAt,
                MAX(Note) AS Note
            FROM voting.NotificationDispatches
            WHERE MeetingId = @MeetingId
            GROUP BY Channel
            ORDER BY Channel;
            """,
            new { meeting.MeetingId }).ToList();

        var reportRows = connection.Query<ReportRow>(
            """
            SELECT
                Title AS Name,
                DocumentType,
                FileUrl,
                PublishedAt
            FROM voting.MeetingDocuments
            WHERE MeetingId = @MeetingId
            ORDER BY PublishedAt, Title;
            """,
            new { meeting.MeetingId }).ToList();

        var auditLogs = connection.Query<AuditLogDto>(
            """
            SELECT TOP 12
                CONVERT(VARCHAR(19), CreatedAt, 120) AS At,
                ActionCode AS Action,
                ActorCode AS Actor,
                Detail AS Note,
                TraceId
            FROM voting.AuditLogs
            WHERE MeetingId = @MeetingId
            ORDER BY CreatedAt DESC, AuditLogId DESC;
            """,
            new { meeting.MeetingId }).ToList();

        var timeline = connection.Query<TimelineDto>(
            """
            SELECT TOP 12 At, Title, Description
            FROM
            (
                SELECT
                    CONVERT(VARCHAR(19), CreatedAt, 120) AS At,
                    CASE
                        WHEN EventType = 'CHECK_IN_APPROVED' THEN N'Admin da xac thuc ticket'
                        WHEN EventType = 'CHECK_IN_DIRECT' THEN N'Check-in tai ban don tiep'
                        ELSE N'Su kien check-in'
                    END AS Title,
                    COALESCE(Note, ShareholderCode) AS Description,
                    CreatedAt AS SortAt
                FROM voting.CheckInEvents
                WHERE MeetingId = @MeetingId

                UNION ALL

                SELECT
                    CONVERT(VARCHAR(19), SubmittedAt, 120) AS At,
                    N'Vote ' + r.ResolutionCode AS Title,
                    v.ShareholderCode + N' bo phieu qua ' + v.SourceChannel AS Description,
                    SubmittedAt AS SortAt
                FROM voting.Votes v
                INNER JOIN voting.Resolutions r ON r.ResolutionId = v.ResolutionId
                WHERE v.MeetingId = @MeetingId

                UNION ALL

                SELECT
                    CONVERT(VARCHAR(19), CreatedAt, 120) AS At,
                    ActionCode AS Title,
                    Detail AS Description,
                    CreatedAt AS SortAt
                FROM voting.AuditLogs
                WHERE MeetingId = @MeetingId
                  AND ActionCode IN ('SNAPSHOT_IMPORTED', 'GUEST_TICKET_APPROVED', 'CHECK_IN_ACCEPTED')
            ) events
            ORDER BY SortAt DESC;
            """,
            new { meeting.MeetingId }).ToList();

        var previewTicket = connection.QueryFirstOrDefault<TicketPreviewRow>(
            """
            SELECT TOP 1
                s.ShareholderCode,
                s.TaxCode,
                t.QrPayload,
                t.HashValue,
                t.ExpiresAt
            FROM voting.ShareholderSnapshots s
            INNER JOIN voting.CheckInTickets t
                ON t.MeetingId = s.MeetingId
               AND t.ShareholderCode = s.ShareholderCode
               AND t.IsRevoked = 0
            WHERE s.MeetingId = @MeetingId
              AND s.IsEligible = 1
            ORDER BY s.ShareholderCode;
            """,
            new { meeting.MeetingId });

        return new WorkflowDashboardData(
            new MeetingOverviewDto(
                meeting.MeetingCode,
                meeting.Title,
                meeting.MeetingDate.ToString("yyyy-MM-dd HH:mm:ss"),
                meeting.Location,
                meeting.Status),
            new ImportStatusDto(
                "VSD XML/CSV",
                $"{meeting.MeetingCode.ToLowerInvariant()}-snapshot.xml",
                FormatDate(importRow.ImportedAt),
                importRow.ImportedRows,
                importRow.InvalidRows,
                "Snapshot chot quyen dang dung cho check-in, vote va audit."),
            notificationRows.Select(item => new NotificationStatusDto(
                item.Channel,
                item.SentCount,
                item.PendingCount,
                FormatDate(item.LastSentAt),
                item.Note ?? "Da dong bo kenh thong bao.")).ToList(),
            reportRows.Select(item => new ReportExportDto(
                item.Name,
                GuessFormat(item.FileUrl),
                item.PublishedAt.HasValue ? "READY" : "PENDING",
                item.DocumentType)).ToList(),
            previewTicket is null
                ? new ShareholderQrDto(string.Empty, meeting.MeetingCode, string.Empty, string.Empty, string.Empty, string.Empty)
                : new ShareholderQrDto(
                    previewTicket.ShareholderCode,
                    meeting.MeetingCode,
                    previewTicket.TaxCode,
                    previewTicket.QrPayload,
                    previewTicket.HashValue,
                    FormatDate(previewTicket.ExpiresAt)),
            auditLogs,
            timeline);
    }

    public TicketState? GetTicketState(string meetingCode, string ticket, string meetingToken)
    {
        using var connection = OpenConnection();
        var meeting = GetMeetingRow(connection, meetingCode);
        if (meeting is null)
        {
            return null;
        }

        return connection.QueryFirstOrDefault<TicketState>(
            """
            SELECT TOP 1
                t.Nonce AS Ticket,
                @MeetingCode AS MeetingCode,
                t.ShareholderCode,
                t.QrPayload,
                t.HashValue,
                CONVERT(VARCHAR(19), t.ExpiresAt, 120) AS ExpiresAt,
                CASE WHEN e.CheckInEventId IS NULL THEN CAST(0 AS bit) ELSE CAST(1 AS bit) END AS IsCheckedIn,
                CASE WHEN t.UsedAt IS NULL THEN CAST(0 AS bit) ELSE CAST(1 AS bit) END AS IsApproved,
                CASE
                    WHEN EXISTS (
                        SELECT 1
                        FROM voting.VoteSessions vs
                        WHERE vs.MeetingId = t.MeetingId
                          AND vs.ShareholderCode = t.ShareholderCode
                          AND vs.RevokedAt IS NULL
                          AND vs.ExpiresAt > SYSUTCDATETIME()
                    ) THEN CAST(1 AS bit)
                    ELSE CAST(0 AS bit)
                END AS CanVote
            FROM voting.CheckInTickets t
            OUTER APPLY
            (
                SELECT TOP 1 CheckInEventId
                FROM voting.CheckInEvents
                WHERE MeetingId = t.MeetingId
                  AND ShareholderCode = t.ShareholderCode
                ORDER BY CreatedAt DESC
            ) e
            WHERE t.MeetingId = @MeetingId
              AND t.Nonce = @Ticket
              AND t.HashValue = @MeetingToken
              AND t.IsRevoked = 0;
            """,
            new { meeting.MeetingId, Ticket = ticket, MeetingCode = meetingCode, MeetingToken = meetingToken });
    }

    public void ApproveTicket(string meetingCode, string ticket, string meetingToken, string actorCode)
    {
        using var connection = OpenConnection();
        var meeting = GetMeetingRow(connection, meetingCode) ?? throw new InvalidOperationException("Khong tim thay ky hop.");
        var ticketRow = connection.QueryFirstOrDefault<TicketRow>(
            """
            SELECT TOP 1 TicketId, MeetingId, ShareholderCode, Nonce
            FROM voting.CheckInTickets
            WHERE MeetingId = @MeetingId
              AND Nonce = @Ticket
              AND HashValue = @MeetingToken
              AND IsRevoked = 0;
            """,
            new { meeting.MeetingId, Ticket = ticket, MeetingToken = meetingToken });

        if (ticketRow is null)
        {
            throw new InvalidOperationException("Khong tim thay ticket QR.");
        }

        using var transaction = connection.BeginTransaction();
        MarkTicketApproved(connection, transaction, meeting, ticketRow, actorCode, "CHECK_IN_APPROVED", "Ban to chuc da xac thuc QR co dong va mo quyen truy cap.");
        transaction.Commit();
    }

    public void CheckInByShareholder(string meetingCode, string shareholderCode, string actorCode, string baseShareholderUrl)
    {
        using var connection = OpenConnection();
        var meeting = GetMeetingRow(connection, meetingCode) ?? throw new InvalidOperationException("Khong tim thay ky hop.");

        using var transaction = connection.BeginTransaction();
        EnsureTickets(connection, transaction, meeting, baseShareholderUrl);

        var ticketRow = connection.QueryFirstOrDefault<TicketRow>(
            """
            SELECT TOP 1 TicketId, MeetingId, ShareholderCode, Nonce
            FROM voting.CheckInTickets
            WHERE MeetingId = @MeetingId
              AND ShareholderCode = @ShareholderCode
              AND IsRevoked = 0
            ORDER BY CreatedAt DESC;
            """,
            new { meeting.MeetingId, ShareholderCode = shareholderCode }, transaction);

        if (ticketRow is null)
        {
            throw new InvalidOperationException("Khong tim thay ticket cua co dong.");
        }

        MarkTicketApproved(connection, transaction, meeting, ticketRow, actorCode, "CHECK_IN_DIRECT", "Check-in truc tiep tai ban don tiep.");
        transaction.Commit();
    }

    public void SaveVote(string meetingCode, string shareholderCode, string resolutionId, IReadOnlyList<string> selectedOptions, string sourceChannel, bool requireActiveSession)
    {
        if (selectedOptions.Count == 0)
        {
            throw new InvalidOperationException("Chua chon phuong an bieu quyet.");
        }

        using var connection = OpenConnection();
        var meeting = GetMeetingRow(connection, meetingCode) ?? throw new InvalidOperationException("Khong tim thay ky hop.");

        var shareholder = connection.QueryFirstOrDefault<ShareholderVoteRow>(
            """
            SELECT TOP 1 ShareholderCode, Shares, VotingPercent
            FROM voting.ShareholderSnapshots
            WHERE MeetingId = @MeetingId
              AND ShareholderCode = @ShareholderCode
              AND IsEligible = 1;
            """,
            new { meeting.MeetingId, ShareholderCode = shareholderCode });

        if (shareholder is null)
        {
            throw new InvalidOperationException("Co dong khong hop le.");
        }

        if (requireActiveSession)
        {
            var hasSession = connection.ExecuteScalar<int>(
                """
                SELECT COUNT(1)
                FROM voting.VoteSessions
                WHERE MeetingId = @MeetingId
                  AND ShareholderCode = @ShareholderCode
                  AND RevokedAt IS NULL
                  AND ExpiresAt > SYSUTCDATETIME();
                """,
                new { meeting.MeetingId, ShareholderCode = shareholderCode });

            if (hasSession == 0)
            {
                throw new InvalidOperationException("Co dong chua duoc mo quyen vote.");
            }
        }

        var resolution = connection.QueryFirstOrDefault<ResolutionVoteRow>(
            """
            SELECT TOP 1 ResolutionId, ResolutionCode
            FROM voting.Resolutions
            WHERE MeetingId = @MeetingId
              AND ResolutionId = @ResolutionId;
            """,
            new { meeting.MeetingId, ResolutionId = Guid.Parse(resolutionId) });

        if (resolution is null)
        {
            throw new InvalidOperationException("Nghi quyet khong ton tai.");
        }

        var optionRows = connection.Query<OptionRow>(
            """
            SELECT OptionId, Label
            FROM voting.ResolutionOptions
            WHERE ResolutionId = @ResolutionId;
            """,
            new { ResolutionId = Guid.Parse(resolutionId) }).ToList();

        var selectedIds = optionRows
            .Where(item => selectedOptions.Contains(item.Label, StringComparer.OrdinalIgnoreCase))
            .Select(item => item.OptionId)
            .ToList();

        if (selectedIds.Count != selectedOptions.Count)
        {
            throw new InvalidOperationException("Lua chon bieu quyet khong hop le.");
        }

        using var transaction = connection.BeginTransaction();

        var existingVoteIds = connection.Query<Guid>(
            """
            SELECT VoteId
            FROM voting.Votes
            WHERE MeetingId = @MeetingId
              AND ResolutionId = @ResolutionId
              AND ShareholderCode = @ShareholderCode;
            """,
            new
            {
                meeting.MeetingId,
                ResolutionId = Guid.Parse(resolutionId),
                ShareholderCode = shareholderCode
            },
            transaction).ToList();

        if (existingVoteIds.Count > 0)
        {
            connection.Execute(
                "DELETE FROM voting.VoteSelections WHERE VoteId IN @VoteIds;",
                new { VoteIds = existingVoteIds },
                transaction);
            connection.Execute(
                "DELETE FROM voting.Votes WHERE VoteId IN @VoteIds;",
                new { VoteIds = existingVoteIds },
                transaction);
        }

        var voteId = Guid.NewGuid();
        var traceId = $"AUD-VOTE-{Guid.NewGuid():N}"[..16].ToUpperInvariant();
        var submittedAt = DateTime.UtcNow;

        connection.Execute(
            """
            INSERT INTO voting.Votes
            (
                VoteId, MeetingId, ResolutionId, ShareholderCode, SharesAtVote,
                VotingPercentAtVote, SubmittedAt, SourceChannel, TraceId
            )
            VALUES
            (
                @VoteId, @MeetingId, @ResolutionId, @ShareholderCode, @SharesAtVote,
                @VotingPercentAtVote, @SubmittedAt, @SourceChannel, @TraceId
            );
            """,
            new
            {
                VoteId = voteId,
                meeting.MeetingId,
                ResolutionId = Guid.Parse(resolutionId),
                ShareholderCode = shareholderCode,
                SharesAtVote = shareholder.Shares,
                VotingPercentAtVote = shareholder.VotingPercent,
                SubmittedAt = submittedAt,
                SourceChannel = sourceChannel,
                TraceId = traceId
            },
            transaction);

        foreach (var optionId in selectedIds)
        {
            connection.Execute(
                """
                INSERT INTO voting.VoteSelections (VoteSelectionId, VoteId, OptionId)
                VALUES (@VoteSelectionId, @VoteId, @OptionId);
                """,
                new
                {
                    VoteSelectionId = Guid.NewGuid(),
                    VoteId = voteId,
                    OptionId = optionId
                },
                transaction);
        }

        connection.Execute(
            """
            INSERT INTO voting.AuditLogs (MeetingId, ActionCode, ActorCode, TraceId, Detail, CreatedAt)
            VALUES (@MeetingId, @ActionCode, @ActorCode, @TraceId, @Detail, SYSUTCDATETIME());
            """,
            new
            {
                meeting.MeetingId,
                ActionCode = "VOTE_CAST",
                ActorCode = shareholderCode,
                TraceId = traceId,
                Detail = $"Nghi quyet {resolution.ResolutionCode} duoc ghi nhan qua {sourceChannel} voi {shareholder.Shares:N0} co phan."
            },
            transaction);

        transaction.Commit();
    }

    private void EnsureSnapshotAudit(SqlConnection connection, SqlTransaction transaction, MeetingRow meeting)
    {
        var hasAudit = connection.ExecuteScalar<int>(
            """
            SELECT COUNT(1)
            FROM voting.AuditLogs
            WHERE MeetingId = @MeetingId
              AND ActionCode = 'SNAPSHOT_IMPORTED';
            """,
            new { meeting.MeetingId },
            transaction);

        if (hasAudit > 0)
        {
            return;
        }

        connection.Execute(
            """
            INSERT INTO voting.AuditLogs (MeetingId, ActionCode, ActorCode, TraceId, Detail, CreatedAt)
            VALUES (@MeetingId, 'SNAPSHOT_IMPORTED', 'ERP VSD Import', @TraceId, @Detail, SYSUTCDATETIME());
            """,
            new
            {
                meeting.MeetingId,
                TraceId = "AUD-IMPORT-0001",
                Detail = "Da import snapshot co dong hop le tu XML/CSV truoc dai hoi."
            },
            transaction);
    }

    private void EnsureTickets(SqlConnection connection, SqlTransaction transaction, MeetingRow meeting, string baseShareholderUrl)
    {
        connection.Execute(
            """
            ;WITH src AS
            (
                SELECT
                    @MeetingId AS MeetingId,
                    s.ShareholderCode,
                    s.TaxCode,
                    LOWER(@MeetingCode) + '-' + LOWER(ISNULL(s.ShareholderCode, '')) AS Nonce,
                    LOWER(CONVERT(VARCHAR(256), HASHBYTES('SHA1', CAST(@MeetingCode + '|' + ISNULL(s.ShareholderCode, '') + '|' + ISNULL(s.TaxCode, '') AS NVARCHAR(4000))), 2)) AS HashValue,
                    ISNULL(@BaseShareholderUrl, '') + '/?ticket=' + LOWER(@MeetingCode) + '-' + LOWER(ISNULL(s.ShareholderCode, ''))
                        + '&meeting=' + @MeetingCode
                        + '&token=' + LOWER(CONVERT(VARCHAR(256), HASHBYTES('SHA1', CAST(@MeetingCode + '|' + ISNULL(s.ShareholderCode, '') + '|' + ISNULL(s.TaxCode, '') AS NVARCHAR(4000))), 2)) AS QrPayload,
                    @ExpiresAt AS ExpiresAt
                FROM voting.ShareholderSnapshots s
                WHERE s.MeetingId = @MeetingId
                  AND s.IsEligible = 1
            )
            MERGE voting.CheckInTickets AS target
            USING src
            ON target.MeetingId = src.MeetingId
               AND target.ShareholderCode = src.ShareholderCode
               AND target.Nonce = src.Nonce
            WHEN MATCHED THEN
                UPDATE SET
                    QrPayload = src.QrPayload,
                    HashValue = src.HashValue,
                    ExpiresAt = src.ExpiresAt,
                    IsRevoked = 0
            WHEN NOT MATCHED THEN
                INSERT
                (
                    TicketId, MeetingId, ShareholderCode, QrPayload, Nonce,
                    HashValue, ExpiresAt, UsedAt, IsRevoked, CreatedAt
                )
                VALUES
                (
                    NEWID(), src.MeetingId, src.ShareholderCode, src.QrPayload, src.Nonce,
                    src.HashValue, src.ExpiresAt, NULL, 0, SYSUTCDATETIME()
                );

            ;WITH src AS
            (
                SELECT
                    @MeetingId AS MeetingId,
                    s.ShareholderCode,
                    LOWER(@MeetingCode) + '-' + LOWER(ISNULL(s.ShareholderCode, '')) AS Nonce
                FROM voting.ShareholderSnapshots s
                WHERE s.MeetingId = @MeetingId
                  AND s.IsEligible = 1
            )
            UPDATE t
            SET t.IsRevoked = CASE WHEN t.Nonce = src.Nonce THEN 0 ELSE 1 END
            FROM voting.CheckInTickets t
            INNER JOIN src
                ON src.MeetingId = t.MeetingId
               AND src.ShareholderCode = t.ShareholderCode
            WHERE t.MeetingId = @MeetingId;

            ;WITH src AS
            (
                SELECT
                    s.ShareholderCode,
                    ISNULL(@BaseShareholderUrl, '') + '/?ticket=' + LOWER(@MeetingCode) + '-' + LOWER(ISNULL(s.ShareholderCode, ''))
                        + '&meeting=' + @MeetingCode
                        + '&token=' + LOWER(CONVERT(VARCHAR(256), HASHBYTES('SHA1', CAST(@MeetingCode + '|' + ISNULL(s.ShareholderCode, '') + '|' + ISNULL(s.TaxCode, '') AS NVARCHAR(4000))), 2)) AS QrPayload
                FROM voting.ShareholderSnapshots s
                WHERE s.MeetingId = @MeetingId
                  AND s.IsEligible = 1
            )
            UPDATE d
            SET d.GuestLink = src.QrPayload
            FROM voting.NotificationDispatches d
            INNER JOIN src
                ON src.ShareholderCode = d.ShareholderCode
            WHERE d.MeetingId = @MeetingId;
            """,
            new
            {
                meeting.MeetingId,
                MeetingCode = meeting.MeetingCode,
                BaseShareholderUrl = baseShareholderUrl.TrimEnd('/'),
                ExpiresAt = meeting.MeetingDate.AddDays(1)
            },
            transaction);
    }

    private void ImportSnapshotFromErp(SqlConnection connection, SqlTransaction transaction, MeetingRow meeting)
    {
        connection.Execute(
            """
            ;WITH rights_source AS
            (
                SELECT
                    v.ma_cd,
                    CAST(COALESCE(v.cp_chua_lk, 0) AS INT) AS cp_chua_lk,
                    v.ngay_input,
                    v.loai,
                    ROW_NUMBER() OVER
                    (
                        PARTITION BY v.ma_cd
                        ORDER BY v.ngay_input DESC, v.ma_cd
                    ) AS rn
                FROM v_dmcodong v
            ),
            src AS
            (
                SELECT
                    @MeetingId AS MeetingId,
                    d.ma_cd AS ShareholderCode,
                    COALESCE(NULLIF(LTRIM(RTRIM(d.ho_ten)), ''), d.ma_cd) AS FullName,
                    COALESCE(NULLIF(LTRIM(RTRIM(d.sdk_cmnd)), ''), NULLIF(LTRIM(RTRIM(d.ma_tra_cuu)), ''), d.ma_cd) AS TaxCode,
                    NULLIF(LTRIM(RTRIM(d.email)), '') AS Email,
                    NULLIF(LTRIM(RTRIM(d.dien_thoai)), '') AS Phone,
                    COALESCE(r.cp_chua_lk, 0) AS Shares,
                    CAST(
                        CASE
                            WHEN SUM(COALESCE(r.cp_chua_lk, 0)) OVER() = 0 THEN 0
                            ELSE ROUND(COALESCE(r.cp_chua_lk, 0) * 100.0 / SUM(COALESCE(r.cp_chua_lk, 0)) OVER(), 2)
                        END AS DECIMAL(9,2)
                    ) AS VotingPercent,
                    CAST(N'COMMON' AS NVARCHAR(50)) AS ShareType,
                    CASE
                        WHEN NULLIF(LTRIM(RTRIM(d.ghi_chu)), '') IS NOT NULL THEN d.ghi_chu
                        WHEN r.loai IS NOT NULL THEN N'Snapshot ' + r.loai
                        ELSE N'Tu tham du'
                    END AS ProxyStatus,
                    CAST(CASE WHEN COALESCE(r.cp_chua_lk, 0) > 0 THEN 1 ELSE 0 END AS bit) AS IsEligible
                FROM dmcodong d
                LEFT JOIN rights_source r
                    ON r.ma_cd = d.ma_cd
                   AND r.rn = 1
            )
            MERGE voting.ShareholderSnapshots AS target
            USING src
            ON target.MeetingId = src.MeetingId
               AND target.ShareholderCode = src.ShareholderCode
            WHEN MATCHED THEN
                UPDATE SET
                    FullName = src.FullName,
                    TaxCode = src.TaxCode,
                    Email = src.Email,
                    Phone = src.Phone,
                    Shares = src.Shares,
                    VotingPercent = src.VotingPercent,
                    ShareType = src.ShareType,
                    ProxyStatus = src.ProxyStatus,
                    IsEligible = src.IsEligible,
                    ImportedAt = SYSUTCDATETIME()
            WHEN NOT MATCHED THEN
                INSERT
                (
                    SnapshotId, MeetingId, ShareholderCode, FullName, TaxCode, Email, Phone,
                    Shares, VotingPercent, ShareType, ProxyStatus, IsEligible
                )
                VALUES
                (
                    NEWID(), src.MeetingId, src.ShareholderCode, src.FullName, src.TaxCode, src.Email, src.Phone,
                    src.Shares, src.VotingPercent, src.ShareType, src.ProxyStatus, src.IsEligible
                );

            ;WITH rights_source AS
            (
                SELECT
                    v.ma_cd,
                    CAST(COALESCE(v.cp_chua_lk, 0) AS INT) AS cp_chua_lk,
                    v.ngay_input,
                    v.loai,
                    ROW_NUMBER() OVER
                    (
                        PARTITION BY v.ma_cd
                        ORDER BY v.ngay_input DESC, v.ma_cd
                    ) AS rn
                FROM v_dmcodong v
            ),
            src AS
            (
                SELECT
                    d.ma_cd AS ShareholderCode,
                    NULLIF(LTRIM(RTRIM(d.email)), '') AS Email
                FROM dmcodong d
                LEFT JOIN rights_source r
                    ON r.ma_cd = d.ma_cd
                   AND r.rn = 1
            )
            INSERT INTO voting.NotificationDispatches
            (
                DispatchId, MeetingId, ShareholderCode, Channel, DeliveryStatus, GuestLink, SentAt, Note
            )
            SELECT
                NEWID(),
                @MeetingId,
                src.ShareholderCode,
                'EMAIL',
                CASE WHEN src.Email IS NULL THEN 'PENDING' ELSE 'READY' END,
                '',
                NULL,
                CASE WHEN src.Email IS NULL THEN N'Chua co email, can gui thu cong hoac SMS.' ELSE N'San sang sinh QR va gui thong bao.' END
            FROM src
            WHERE NOT EXISTS
            (
                SELECT 1
                FROM voting.NotificationDispatches d
                WHERE d.MeetingId = @MeetingId
                  AND d.ShareholderCode = src.ShareholderCode
                  AND d.Channel = 'EMAIL'
            );
            """,
            new { meeting.MeetingId },
            transaction);
    }

    private void MarkTicketApproved(
        SqlConnection connection,
        SqlTransaction transaction,
        MeetingRow meeting,
        TicketRow ticketRow,
        string actorCode,
        string eventType,
        string note)
    {
        connection.Execute(
            """
            UPDATE voting.CheckInTickets
            SET UsedAt = COALESCE(UsedAt, SYSUTCDATETIME())
            WHERE TicketId = @TicketId;
            """,
            new { ticketRow.TicketId },
            transaction);

        UpsertVoteSession(connection, transaction, meeting, ticketRow.ShareholderCode, ticketRow.Nonce);

        connection.Execute(
            """
            INSERT INTO voting.CheckInEvents
            (
                CheckInEventId, MeetingId, ShareholderCode, TicketId,
                EventType, DeviceName, CreatedAt, Note
            )
            VALUES
            (
                @CheckInEventId, @MeetingId, @ShareholderCode, @TicketId,
                @EventType, @DeviceName, SYSUTCDATETIME(), @Note
            );
            """,
            new
            {
                CheckInEventId = Guid.NewGuid(),
                meeting.MeetingId,
                ticketRow.ShareholderCode,
                ticketRow.TicketId,
                EventType = eventType,
                DeviceName = "mobile-admin",
                Note = $"{note} Actor: {actorCode}"
            },
            transaction);

        connection.Execute(
            """
            INSERT INTO voting.AuditLogs (MeetingId, ActionCode, ActorCode, TraceId, Detail, CreatedAt)
            VALUES (@MeetingId, @ActionCode, @ActorCode, @TraceId, @Detail, SYSUTCDATETIME());
            """,
            new
            {
                meeting.MeetingId,
                ActionCode = eventType == "CHECK_IN_DIRECT" ? "CHECK_IN_ACCEPTED" : "GUEST_TICKET_APPROVED",
                ActorCode = ticketRow.ShareholderCode,
                TraceId = $"AUD-CHK-{Guid.NewGuid():N}"[..16].ToUpperInvariant(),
                Detail = note
            },
            transaction);
    }

    private static void UpsertVoteSession(SqlConnection connection, SqlTransaction transaction, MeetingRow meeting, string shareholderCode, string ticket)
    {
        var existingSessionId = connection.ExecuteScalar<Guid?>(
            """
            SELECT TOP 1 SessionId
            FROM voting.VoteSessions
            WHERE MeetingId = @MeetingId
              AND ShareholderCode = @ShareholderCode
            ORDER BY IssuedAt DESC;
            """,
            new { meeting.MeetingId, ShareholderCode = shareholderCode },
            transaction);

        var now = DateTime.UtcNow;
        var expiresAt = meeting.MeetingDate.AddDays(1);
        var tokenHash = BuildHash(ticket);

        if (existingSessionId.HasValue)
        {
            connection.Execute(
                """
                UPDATE voting.VoteSessions
                SET AccessTokenHash = @AccessTokenHash,
                    IssuedAt = @IssuedAt,
                    ExpiresAt = @ExpiresAt,
                    RevokedAt = NULL
                WHERE SessionId = @SessionId;
                """,
                new
                {
                    SessionId = existingSessionId.Value,
                    AccessTokenHash = tokenHash,
                    IssuedAt = now,
                    ExpiresAt = expiresAt
                },
                transaction);
            return;
        }

        connection.Execute(
            """
            INSERT INTO voting.VoteSessions
            (
                SessionId, MeetingId, ShareholderCode, AccessTokenHash,
                RefreshTokenHash, DeviceCode, IssuedAt, ExpiresAt, RevokedAt
            )
            VALUES
            (
                @SessionId, @MeetingId, @ShareholderCode, @AccessTokenHash,
                NULL, @DeviceCode, @IssuedAt, @ExpiresAt, NULL
            );
            """,
            new
            {
                SessionId = Guid.NewGuid(),
                meeting.MeetingId,
                ShareholderCode = shareholderCode,
                AccessTokenHash = tokenHash,
                DeviceCode = "shareholder-web",
                IssuedAt = now,
                ExpiresAt = expiresAt
            },
            transaction);
    }

    private MeetingRow? GetMeetingRow(SqlConnection connection, string meetingCode)
    {
        return connection.QueryFirstOrDefault<MeetingRow>(
            """
            SELECT TOP 1 MeetingId, MeetingCode, Title, MeetingDate, Location, Status
            FROM voting.Meetings
            WHERE MeetingCode = @MeetingCode;
            """,
            new { MeetingCode = meetingCode });
    }

    private SqlConnection OpenConnection()
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            throw new InvalidOperationException("Chua cau hinh ket noi SQL Server.");
        }

        var connection = new SqlConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private static string BuildTicket(string meetingCode, string shareholderCode)
    {
        return $"{meetingCode.ToLowerInvariant()}-{shareholderCode.ToLowerInvariant()}";
    }

    private static string BuildShareholderLink(string baseShareholderUrl, string meetingCode, string ticket, string meetingToken)
    {
        return $"{baseShareholderUrl.TrimEnd('/')}/?ticket={ticket}&meeting={meetingCode}&token={meetingToken}";
    }

    private static string BuildHash(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    }

    private static string BuildMeetingToken(string meetingCode, string shareholderCode, string taxCode)
    {
        return BuildHash($"{meetingCode}|{shareholderCode}|{taxCode}");
    }

    private static string GuessFormat(string? fileUrl)
    {
        if (string.IsNullOrWhiteSpace(fileUrl))
        {
            return "DATA";
        }

        return Path.GetExtension(fileUrl).TrimStart('.').ToUpperInvariant() switch
        {
            "" => "DATA",
            var extension => extension
        };
    }

    private static string FormatDate(DateTime? value)
    {
        return value?.ToString("yyyy-MM-dd HH:mm:ss") ?? string.Empty;
    }

    private sealed class MeetingRow
    {
        public Guid MeetingId { get; init; }
        public string MeetingCode { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public DateTime MeetingDate { get; init; }
        public string Location { get; init; } = string.Empty;
        public string Status { get; init; } = string.Empty;
    }

    private sealed class ImportStatusRow
    {
        public int ImportedRows { get; init; }
        public int InvalidRows { get; init; }
        public DateTime? ImportedAt { get; init; }
    }

    private sealed class NotificationStatusRow
    {
        public string Channel { get; init; } = string.Empty;
        public int SentCount { get; init; }
        public int PendingCount { get; init; }
        public DateTime? LastSentAt { get; init; }
        public string? Note { get; init; }
    }

    private sealed class ReportRow
    {
        public string Name { get; init; } = string.Empty;
        public string DocumentType { get; init; } = string.Empty;
        public string? FileUrl { get; init; }
        public DateTime? PublishedAt { get; init; }
    }

    private sealed class TicketPreviewRow
    {
        public string ShareholderCode { get; init; } = string.Empty;
        public string TaxCode { get; init; } = string.Empty;
        public string QrPayload { get; init; } = string.Empty;
        public string HashValue { get; init; } = string.Empty;
        public DateTime? ExpiresAt { get; init; }
    }

    private sealed class TicketRow
    {
        public Guid TicketId { get; init; }
        public Guid MeetingId { get; init; }
        public string ShareholderCode { get; init; } = string.Empty;
        public string Nonce { get; init; } = string.Empty;
    }

    private sealed class ShareholderVoteRow
    {
        public string ShareholderCode { get; init; } = string.Empty;
        public int Shares { get; init; }
        public decimal VotingPercent { get; init; }
    }

    private sealed class ResolutionVoteRow
    {
        public Guid ResolutionId { get; init; }
        public string ResolutionCode { get; init; } = string.Empty;
    }

    private sealed class OptionRow
    {
        public Guid OptionId { get; init; }
        public string Label { get; init; } = string.Empty;
    }
}

public sealed record WorkflowDashboardData(
    MeetingOverviewDto Meeting,
    ImportStatusDto ImportStatus,
    IReadOnlyList<NotificationStatusDto> Notifications,
    IReadOnlyList<ReportExportDto> Reports,
    ShareholderQrDto ShareholderQr,
    IReadOnlyList<AuditLogDto> AuditLogs,
    IReadOnlyList<TimelineDto> Timeline);

public sealed class TicketState
{
    public string Ticket { get; init; } = string.Empty;
    public string MeetingCode { get; init; } = string.Empty;
    public string ShareholderCode { get; init; } = string.Empty;
    public string QrPayload { get; init; } = string.Empty;
    public string HashValue { get; init; } = string.Empty;
    public string ExpiresAt { get; init; } = string.Empty;
    public bool IsCheckedIn { get; init; }
    public bool IsApproved { get; init; }
    public bool CanVote { get; init; }
}
