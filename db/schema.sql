-- =====================================================================
-- SIS ERP SME Voting
-- SQL Server schema
-- Muc tieu:
-- 1. Luu snapshot co dong chot quyen truoc dai hoi
-- 2. Ho tro QR one-time, check-in, voting weighted theo co phan
-- 3. Luu audit trail day du de phuc vu kiem tra / phap ly
-- =====================================================================

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'voting')
BEGIN
    EXEC('CREATE SCHEMA voting');
END;
GO

-- Tai khoan admin dang nhap vao web ban to chuc.
CREATE TABLE voting.AdminUsers
(
    AdminUserId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    Username NVARCHAR(100) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(128) NOT NULL,
    DisplayName NVARCHAR(200) NOT NULL,
    RoleCode NVARCHAR(50) NOT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

-- Danh sach ky hop / dai hoi.
CREATE TABLE voting.Meetings
(
    MeetingId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    MeetingCode NVARCHAR(50) NOT NULL UNIQUE,
    Title NVARCHAR(300) NOT NULL,
    MeetingDate DATETIME2 NOT NULL,
    Location NVARCHAR(300) NOT NULL,
    Status NVARCHAR(30) NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

-- Snapshot co dong duoc import tu VSD.
CREATE TABLE voting.ShareholderSnapshots
(
    SnapshotId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    ShareholderCode NVARCHAR(50) NOT NULL,
    FullName NVARCHAR(250) NOT NULL,
    TaxCode NVARCHAR(50) NOT NULL,
    Email NVARCHAR(250) NULL,
    Phone NVARCHAR(50) NULL,
    Shares INT NOT NULL,
    VotingPercent DECIMAL(9,2) NOT NULL,
    ShareType NVARCHAR(50) NOT NULL,
    ProxyStatus NVARCHAR(50) NOT NULL,
    IsEligible BIT NOT NULL,
    ImportedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_ShareholderSnapshots_Meetings FOREIGN KEY (MeetingId) REFERENCES voting.Meetings(MeetingId),
    CONSTRAINT UQ_ShareholderSnapshots UNIQUE (MeetingId, ShareholderCode)
);
GO

-- QR / token one-time use cho check-in.
CREATE TABLE voting.CheckInTickets
(
    TicketId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    ShareholderCode NVARCHAR(50) NOT NULL,
    QrPayload NVARCHAR(500) NOT NULL,
    Nonce NVARCHAR(100) NOT NULL,
    HashValue NVARCHAR(256) NOT NULL,
    ExpiresAt DATETIME2 NOT NULL,
    UsedAt DATETIME2 NULL,
    IsRevoked BIT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_CheckInTickets_Meetings FOREIGN KEY (MeetingId) REFERENCES voting.Meetings(MeetingId),
    CONSTRAINT UQ_CheckInTickets UNIQUE (MeetingId, ShareholderCode, Nonce)
);
GO

-- Phien dang nhap vote sau khi check-in hop le.
CREATE TABLE voting.VoteSessions
(
    SessionId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    ShareholderCode NVARCHAR(50) NOT NULL,
    AccessTokenHash NVARCHAR(256) NOT NULL,
    RefreshTokenHash NVARCHAR(256) NULL,
    DeviceCode NVARCHAR(100) NULL,
    IssuedAt DATETIME2 NOT NULL,
    ExpiresAt DATETIME2 NOT NULL,
    RevokedAt DATETIME2 NULL,
    CONSTRAINT FK_VoteSessions_Meetings FOREIGN KEY (MeetingId) REFERENCES voting.Meetings(MeetingId)
);
GO

-- Nghi quyet / noi dung bieu quyet.
CREATE TABLE voting.Resolutions
(
    ResolutionId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    ResolutionCode NVARCHAR(50) NOT NULL,
    Category NVARCHAR(100) NOT NULL,
    Title NVARCHAR(300) NOT NULL,
    Description NVARCHAR(MAX) NOT NULL,
    VoteType NVARCHAR(30) NOT NULL,
    ApprovalThreshold DECIMAL(5,2) NOT NULL,
    SortOrder INT NOT NULL,
    CONSTRAINT FK_Resolutions_Meetings FOREIGN KEY (MeetingId) REFERENCES voting.Meetings(MeetingId),
    CONSTRAINT UQ_Resolutions UNIQUE (MeetingId, ResolutionCode)
);
GO

-- Lua chon cho tung nghi quyet.
CREATE TABLE voting.ResolutionOptions
(
    OptionId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    ResolutionId UNIQUEIDENTIFIER NOT NULL,
    OptionCode NVARCHAR(50) NOT NULL,
    Label NVARCHAR(200) NOT NULL,
    SortOrder INT NOT NULL,
    CONSTRAINT FK_ResolutionOptions_Resolutions FOREIGN KEY (ResolutionId) REFERENCES voting.Resolutions(ResolutionId),
    CONSTRAINT UQ_ResolutionOptions UNIQUE (ResolutionId, OptionCode)
);
GO

-- Tai lieu hop, bien ban, nghi quyet dinh kem cho dai hoi.
CREATE TABLE voting.MeetingDocuments
(
    DocumentId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    DocumentType NVARCHAR(50) NOT NULL,
    Title NVARCHAR(300) NOT NULL,
    FileUrl NVARCHAR(500) NULL,
    PublishedAt DATETIME2 NULL,
    CONSTRAINT FK_MeetingDocuments_Meetings FOREIGN KEY (MeetingId) REFERENCES voting.Meetings(MeetingId)
);
GO

-- Log gui email / SMS / portal message den co dong.
CREATE TABLE voting.NotificationDispatches
(
    DispatchId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    ShareholderCode NVARCHAR(50) NOT NULL,
    Channel NVARCHAR(30) NOT NULL,
    DeliveryStatus NVARCHAR(30) NOT NULL,
    GuestLink NVARCHAR(500) NOT NULL,
    SentAt DATETIME2 NULL,
    Note NVARCHAR(500) NULL,
    CONSTRAINT FK_NotificationDispatches_Meetings FOREIGN KEY (MeetingId) REFERENCES voting.Meetings(MeetingId)
);
GO

-- Lich su scan/check-in de truy vet thuc te tai ban don tiep.
CREATE TABLE voting.CheckInEvents
(
    CheckInEventId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    ShareholderCode NVARCHAR(50) NOT NULL,
    TicketId UNIQUEIDENTIFIER NULL,
    EventType NVARCHAR(30) NOT NULL,
    DeviceName NVARCHAR(100) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    Note NVARCHAR(500) NULL,
    CONSTRAINT FK_CheckInEvents_Meetings FOREIGN KEY (MeetingId) REFERENCES voting.Meetings(MeetingId)
);
GO

-- Phieu vote da ghi nhan.
CREATE TABLE voting.Votes
(
    VoteId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    ResolutionId UNIQUEIDENTIFIER NOT NULL,
    ShareholderCode NVARCHAR(50) NOT NULL,
    SharesAtVote INT NOT NULL,
    VotingPercentAtVote DECIMAL(9,2) NOT NULL,
    SubmittedAt DATETIME2 NOT NULL,
    SourceChannel NVARCHAR(30) NOT NULL,
    TraceId NVARCHAR(100) NOT NULL,
    CONSTRAINT FK_Votes_Meetings FOREIGN KEY (MeetingId) REFERENCES voting.Meetings(MeetingId),
    CONSTRAINT FK_Votes_Resolutions FOREIGN KEY (ResolutionId) REFERENCES voting.Resolutions(ResolutionId)
);
GO

-- Danh sach lua chon trong phieu.
CREATE TABLE voting.VoteSelections
(
    VoteSelectionId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    VoteId UNIQUEIDENTIFIER NOT NULL,
    OptionId UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT FK_VoteSelections_Votes FOREIGN KEY (VoteId) REFERENCES voting.Votes(VoteId),
    CONSTRAINT FK_VoteSelections_ResolutionOptions FOREIGN KEY (OptionId) REFERENCES voting.ResolutionOptions(OptionId)
);
GO

-- Audit trail append-only.
CREATE TABLE voting.AuditLogs
(
    AuditLogId BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    ActionCode NVARCHAR(80) NOT NULL,
    ActorCode NVARCHAR(50) NOT NULL,
    TraceId NVARCHAR(100) NOT NULL,
    Detail NVARCHAR(MAX) NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_AuditLogs_Meetings FOREIGN KEY (MeetingId) REFERENCES voting.Meetings(MeetingId)
);
GO

CREATE INDEX IX_ShareholderSnapshots_MeetingId ON voting.ShareholderSnapshots(MeetingId);
CREATE INDEX IX_CheckInTickets_MeetingId_ShareholderCode ON voting.CheckInTickets(MeetingId, ShareholderCode);
CREATE INDEX IX_Votes_MeetingId_ResolutionId ON voting.Votes(MeetingId, ResolutionId);
CREATE INDEX IX_AuditLogs_MeetingId_CreatedAt ON voting.AuditLogs(MeetingId, CreatedAt DESC);
GO
