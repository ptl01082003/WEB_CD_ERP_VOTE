/*
  Production upgrade schema scaffold
  Muc tieu:
  - Ho tro snapshot co dong
  - Ticket QR one-time
  - Check-in / approve / vote
  - Weighted vote
  - Threshold theo nghi quyet
  - Audit log
*/

IF OBJECT_ID('dbo.AuditLogs', 'U') IS NOT NULL DROP TABLE dbo.AuditLogs;
IF OBJECT_ID('dbo.VoteAggregates', 'U') IS NOT NULL DROP TABLE dbo.VoteAggregates;
IF OBJECT_ID('dbo.Votes', 'U') IS NOT NULL DROP TABLE dbo.Votes;
IF OBJECT_ID('dbo.ResolutionOptions', 'U') IS NOT NULL DROP TABLE dbo.ResolutionOptions;
IF OBJECT_ID('dbo.Resolutions', 'U') IS NOT NULL DROP TABLE dbo.Resolutions;
IF OBJECT_ID('dbo.CheckIns', 'U') IS NOT NULL DROP TABLE dbo.CheckIns;
IF OBJECT_ID('dbo.Tickets', 'U') IS NOT NULL DROP TABLE dbo.Tickets;
IF OBJECT_ID('dbo.ShareholderSnapshots', 'U') IS NOT NULL DROP TABLE dbo.ShareholderSnapshots;
IF OBJECT_ID('dbo.Meetings', 'U') IS NOT NULL DROP TABLE dbo.Meetings;

CREATE TABLE dbo.Meetings (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
    MeetingCode NVARCHAR(50) NOT NULL UNIQUE,
    Title NVARCHAR(255) NOT NULL,
    MeetingDate DATETIME2 NOT NULL,
    Status NVARCHAR(30) NOT NULL DEFAULT 'DRAFT',
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.ShareholderSnapshots (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    ShareholderCode NVARCHAR(50) NOT NULL,
    FullName NVARCHAR(255) NOT NULL,
    Email NVARCHAR(255) NULL,
    Phone NVARCHAR(50) NULL,
    Shares BIGINT NOT NULL,
    VotingWeight BIGINT NOT NULL,
    TaxCode NVARCHAR(50) NULL,
    IsProxy BIT NOT NULL DEFAULT 0,
    ProxyForShareholderCode NVARCHAR(50) NULL,
    SnapshotStatus NVARCHAR(30) NOT NULL DEFAULT 'ACTIVE',
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_ShareholderSnapshots_Meetings FOREIGN KEY (MeetingId) REFERENCES dbo.Meetings(Id)
);

CREATE UNIQUE INDEX IX_ShareholderSnapshots_Meeting_Shareholder
ON dbo.ShareholderSnapshots(MeetingId, ShareholderCode);

CREATE TABLE dbo.Tickets (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    ShareholderSnapshotId UNIQUEIDENTIFIER NOT NULL,
    TicketCode NVARCHAR(150) NOT NULL,
    PublicToken NVARCHAR(200) NOT NULL,
    Signature NVARCHAR(255) NULL,
    ExpiresAt DATETIME2 NULL,
    RevokedAt DATETIME2 NULL,
    FirstScannedAt DATETIME2 NULL,
    ApprovedAt DATETIME2 NULL,
    ApprovedBy NVARCHAR(100) NULL,
    VoteEnabledAt DATETIME2 NULL,
    TicketState NVARCHAR(30) NOT NULL DEFAULT 'NEW',
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Tickets_Meetings FOREIGN KEY (MeetingId) REFERENCES dbo.Meetings(Id),
    CONSTRAINT FK_Tickets_ShareholderSnapshots FOREIGN KEY (ShareholderSnapshotId) REFERENCES dbo.ShareholderSnapshots(Id)
);

CREATE UNIQUE INDEX IX_Tickets_TicketCode ON dbo.Tickets(TicketCode);
CREATE UNIQUE INDEX IX_Tickets_PublicToken ON dbo.Tickets(PublicToken);

CREATE TABLE dbo.CheckIns (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    ShareholderSnapshotId UNIQUEIDENTIFIER NOT NULL,
    TicketId UNIQUEIDENTIFIER NOT NULL,
    CheckedInAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CheckedInBy NVARCHAR(100) NULL,
    DeviceCode NVARCHAR(100) NULL,
    IpAddress NVARCHAR(64) NULL,
    Result NVARCHAR(30) NOT NULL DEFAULT 'APPROVED',
    CONSTRAINT FK_CheckIns_Meetings FOREIGN KEY (MeetingId) REFERENCES dbo.Meetings(Id),
    CONSTRAINT FK_CheckIns_ShareholderSnapshots FOREIGN KEY (ShareholderSnapshotId) REFERENCES dbo.ShareholderSnapshots(Id),
    CONSTRAINT FK_CheckIns_Tickets FOREIGN KEY (TicketId) REFERENCES dbo.Tickets(Id)
);

CREATE INDEX IX_CheckIns_Meeting_CheckedInAt ON dbo.CheckIns(MeetingId, CheckedInAt);

CREATE TABLE dbo.Resolutions (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    ResolutionCode NVARCHAR(50) NOT NULL,
    Title NVARCHAR(255) NOT NULL,
    Category NVARCHAR(50) NOT NULL,
    VoteType NVARCHAR(30) NOT NULL,        -- single, multiple
    CountingMethod NVARCHAR(30) NOT NULL,  -- share_weighted, headcount
    ApprovalThresholdPercent DECIMAL(5,2) NOT NULL DEFAULT 51,
    MaxSelectableOptions INT NULL,
    AllowAbstain BIT NOT NULL DEFAULT 1,
    RequiresCheckIn BIT NOT NULL DEFAULT 1,
    RequiresAdminOpen BIT NOT NULL DEFAULT 1,
    Status NVARCHAR(30) NOT NULL DEFAULT 'DRAFT',
    DisplayOrder INT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Resolutions_Meetings FOREIGN KEY (MeetingId) REFERENCES dbo.Meetings(Id)
);

CREATE UNIQUE INDEX IX_Resolutions_Meeting_Code
ON dbo.Resolutions(MeetingId, ResolutionCode);

CREATE TABLE dbo.ResolutionOptions (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
    ResolutionId UNIQUEIDENTIFIER NOT NULL,
    OptionValue NVARCHAR(100) NOT NULL,
    OptionLabel NVARCHAR(255) NOT NULL,
    CandidateCode NVARCHAR(50) NULL,
    DisplayOrder INT NOT NULL DEFAULT 0,
    CONSTRAINT FK_ResolutionOptions_Resolutions FOREIGN KEY (ResolutionId) REFERENCES dbo.Resolutions(Id)
);

CREATE TABLE dbo.Votes (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    ResolutionId UNIQUEIDENTIFIER NOT NULL,
    ShareholderSnapshotId UNIQUEIDENTIFIER NOT NULL,
    TicketId UNIQUEIDENTIFIER NOT NULL,
    SelectedOptionValue NVARCHAR(100) NOT NULL,
    VoteWeight BIGINT NOT NULL,
    IdempotencyKey NVARCHAR(100) NULL,
    VotedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    SourceIp NVARCHAR(64) NULL,
    SourceDevice NVARCHAR(100) NULL,
    CONSTRAINT FK_Votes_Meetings FOREIGN KEY (MeetingId) REFERENCES dbo.Meetings(Id),
    CONSTRAINT FK_Votes_Resolutions FOREIGN KEY (ResolutionId) REFERENCES dbo.Resolutions(Id),
    CONSTRAINT FK_Votes_ShareholderSnapshots FOREIGN KEY (ShareholderSnapshotId) REFERENCES dbo.ShareholderSnapshots(Id),
    CONSTRAINT FK_Votes_Tickets FOREIGN KEY (TicketId) REFERENCES dbo.Tickets(Id)
);

CREATE UNIQUE INDEX IX_Votes_UniquePerResolution
ON dbo.Votes(MeetingId, ResolutionId, ShareholderSnapshotId);

CREATE TABLE dbo.VoteAggregates (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
    MeetingId UNIQUEIDENTIFIER NOT NULL,
    ResolutionId UNIQUEIDENTIFIER NOT NULL,
    AgreeWeight BIGINT NOT NULL DEFAULT 0,
    DisagreeWeight BIGINT NOT NULL DEFAULT 0,
    AbstainWeight BIGINT NOT NULL DEFAULT 0,
    TotalVoters INT NOT NULL DEFAULT 0,
    UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_VoteAggregates_Meetings FOREIGN KEY (MeetingId) REFERENCES dbo.Meetings(Id),
    CONSTRAINT FK_VoteAggregates_Resolutions FOREIGN KEY (ResolutionId) REFERENCES dbo.Resolutions(Id)
);

CREATE UNIQUE INDEX IX_VoteAggregates_Meeting_Resolution
ON dbo.VoteAggregates(MeetingId, ResolutionId);

CREATE TABLE dbo.AuditLogs (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
    MeetingId UNIQUEIDENTIFIER NULL,
    Actor NVARCHAR(100) NULL,
    ActionType NVARCHAR(100) NOT NULL,
    EntityType NVARCHAR(100) NULL,
    EntityId NVARCHAR(100) NULL,
    Details NVARCHAR(MAX) NULL,
    IpAddress NVARCHAR(64) NULL,
    DeviceCode NVARCHAR(100) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE INDEX IX_AuditLogs_Meeting_CreatedAt
ON dbo.AuditLogs(MeetingId, CreatedAt);

/*
  TODO backend:
  1. Vote transaction:
     - validate ticket state
     - validate resolution status = OPEN
     - validate shareholder has not voted
     - insert Votes
     - update VoteAggregates
     - write AuditLogs
  2. Realtime:
     - push delta event only
  3. Security:
     - JWT + RBAC + refresh token
*/
