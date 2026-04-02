-- Clean ASCII seed for workflow demo / dev bootstrap

IF NOT EXISTS (SELECT 1 FROM voting.AdminUsers WHERE Username = 'sas')
BEGIN
    INSERT INTO voting.AdminUsers (AdminUserId, Username, PasswordHash, DisplayName, RoleCode, IsActive)
    VALUES
    (
        NEWID(),
        'sas',
        LOWER(CONVERT(VARCHAR(128), HASHBYTES('SHA2_256', '123'), 2)),
        N'Ban to chuc',
        'ADMIN',
        1
    );
END;

IF NOT EXISTS (SELECT 1 FROM voting.AdminUsers WHERE Username = 'audit')
BEGIN
    INSERT INTO voting.AdminUsers (AdminUserId, Username, PasswordHash, DisplayName, RoleCode, IsActive)
    VALUES
    (
        NEWID(),
        'audit',
        LOWER(CONVERT(VARCHAR(128), HASHBYTES('SHA2_256', '123'), 2)),
        N'Ban kiem tra',
        'AUDITOR',
        1
    );
END;

DECLARE @MeetingId UNIQUEIDENTIFIER = '11111111-1111-1111-1111-111111111111';
DECLARE @ResolutionAnnual UNIQUEIDENTIFIER = '22222222-2222-2222-2222-222222222221';
DECLARE @ResolutionDividend UNIQUEIDENTIFIER = '22222222-2222-2222-2222-222222222222';
DECLARE @ResolutionBoard UNIQUEIDENTIFIER = '22222222-2222-2222-2222-222222222223';

IF NOT EXISTS (SELECT 1 FROM voting.Meetings WHERE MeetingId = @MeetingId)
BEGIN
    INSERT INTO voting.Meetings (MeetingId, MeetingCode, Title, MeetingDate, Location, Status)
    VALUES (@MeetingId, 'DHCD-2026', N'Dai hoi dong co dong thuong nien 2026', '2026-04-02T09:00:00', N'TP.HCM', 'OPEN');
END;

IF NOT EXISTS (SELECT 1 FROM voting.ShareholderSnapshots WHERE MeetingId = @MeetingId AND ShareholderCode = 'CD001')
BEGIN
    INSERT INTO voting.ShareholderSnapshots
    (
        SnapshotId, MeetingId, ShareholderCode, FullName, TaxCode, Email, Phone,
        Shares, VotingPercent, ShareType, ProxyStatus, IsEligible
    )
    VALUES
    (NEWID(), @MeetingId, 'CD001', N'Nguyen Thi Minh Chau', '0301456789', 'chau.nguyen@sis.local', '0903123456', 320000, 32.00, 'COMMON', N'Tu tham du', 1),
    (NEWID(), @MeetingId, 'CD002', N'Tran Duc Hieu', '0301894561', 'hieu.tran@sis.local', '0903987654', 210000, 21.00, 'COMMON', N'Uy quyen hop le', 1),
    (NEWID(), @MeetingId, 'CD003', N'Le Hoang Nam', '0302456123', 'nam.le@sis.local', '0911222333', 145000, 14.50, 'COMMON', N'Tu tham du', 1),
    (NEWID(), @MeetingId, 'CD004', N'Pham Quynh Huong', '0303187645', 'huong.pham@sis.local', '0988111222', 125000, 12.50, 'COMMON', N'Uy quyen hop le', 1);
END;

IF NOT EXISTS (SELECT 1 FROM voting.Resolutions WHERE ResolutionId = @ResolutionAnnual)
BEGIN
    INSERT INTO voting.Resolutions
    (ResolutionId, MeetingId, ResolutionCode, Category, Title, Description, VoteType, ApprovalThreshold, SortOrder)
    VALUES
    (@ResolutionAnnual, @MeetingId, '1.1', N'Bao cao', N'Thong qua bao cao nam', N'Bao cao HDQT, Ban dieu hanh, BCTC kiem toan, Ban kiem soat', 'single', 51.00, 1),
    (@ResolutionDividend, @MeetingId, '1.2', N'Tai chinh', N'Phan phoi loi nhuan', N'Co tuc 15 phan tram tien mat, trich quy 10 phan tram loi nhuan sau thue', 'weighted', 51.00, 2),
    (@ResolutionBoard, @MeetingId, '1.3', N'Nhan su', N'Bau thanh vien HDQT va Ban kiem soat', N'Bau theo danh sach ung vien', 'multiple', 65.00, 3);
END;

IF NOT EXISTS (SELECT 1 FROM voting.ResolutionOptions WHERE ResolutionId = @ResolutionAnnual)
BEGIN
    INSERT INTO voting.ResolutionOptions (OptionId, ResolutionId, OptionCode, Label, SortOrder)
    VALUES
    (NEWID(), @ResolutionAnnual, 'APPROVE', N'Tan thanh', 1),
    (NEWID(), @ResolutionAnnual, 'REJECT', N'Khong tan thanh', 2),
    (NEWID(), @ResolutionAnnual, 'BLANK', N'Khong y kien', 3),
    (NEWID(), @ResolutionDividend, 'APPROVE', N'Thong qua', 1),
    (NEWID(), @ResolutionDividend, 'REJECT', N'Khong thong qua', 2),
    (NEWID(), @ResolutionBoard, 'A', N'Ung vien A', 1),
    (NEWID(), @ResolutionBoard, 'B', N'Ung vien B', 2),
    (NEWID(), @ResolutionBoard, 'C', N'Ung vien C', 3);
END;

IF NOT EXISTS (SELECT 1 FROM voting.MeetingDocuments WHERE MeetingId = @MeetingId)
BEGIN
    INSERT INTO voting.MeetingDocuments (DocumentId, MeetingId, DocumentType, Title, FileUrl, PublishedAt)
    VALUES
    (NEWID(), @MeetingId, 'NOTICE', N'Thong bao hop dai hoi', '/docs/notice.pdf', '2026-04-01T08:00:00'),
    (NEWID(), @MeetingId, 'REPORT', N'Bo bao cao nam', '/docs/reports.pdf', '2026-04-01T08:15:00'),
    (NEWID(), @MeetingId, 'MINUTES_TEMPLATE', N'Mau bien ban dai hoi', '/docs/minutes-template.pdf', '2026-04-01T08:30:00');
END;

IF NOT EXISTS (SELECT 1 FROM voting.NotificationDispatches WHERE MeetingId = @MeetingId)
BEGIN
    INSERT INTO voting.NotificationDispatches (DispatchId, MeetingId, ShareholderCode, Channel, DeliveryStatus, GuestLink, SentAt, Note)
    VALUES
    (NEWID(), @MeetingId, 'CD001', 'EMAIL', 'SENT', 'http://localhost:5173/?ticket=seed-cd001', '2026-04-01T19:00:00', N'Da gui QR link'),
    (NEWID(), @MeetingId, 'CD002', 'SMS', 'SENT', 'http://localhost:5173/?ticket=seed-cd002', '2026-04-01T19:05:00', N'Da gui SMS'),
    (NEWID(), @MeetingId, 'CD003', 'PORTAL', 'SENT', 'http://localhost:5173/?ticket=seed-cd003', '2026-04-01T19:10:00', N'Da dang cong thong tin');
END;
