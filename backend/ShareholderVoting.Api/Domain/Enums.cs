namespace ShareholderVoting.Api.Domain;

public enum MeetingStatus
{
    Draft = 0,
    SnapshotFrozen = 1,
    CheckinOpen = 2,
    CheckinClosed = 3,
    VotingInProgress = 4,
    Completed = 5,
    Cancelled = 6
}

public enum TicketStatus
{
    New = 0,
    CheckedIn = 1,
    ApprovedForVote = 2,
    Voted = 3,
    Expired = 4,
    Revoked = 5
}

public enum ResolutionStatus
{
    Draft = 0,
    Open = 1,
    Closed = 2,
    Finalized = 3,
    Cancelled = 4
}

public enum VoteType
{
    SingleChoice = 0,
    MultipleChoice = 1
}

public enum DenominatorRule
{
    PresentShares = 0,
    EligibleShares = 1,
    ValidVotesExcludingAbstain = 2,
    ValidVotesIncludingAbstain = 3
}

public enum AuditAction
{
    AdminLogin = 0,
    MeetingCreated = 1,
    MeetingStatusChanged = 2,
    SnapshotImported = 3,
    SnapshotFrozen = 4,
    TicketGenerated = 5,
    TicketRevoked = 6,
    CheckinAttempted = 7,
    CheckinSucceeded = 8,
    CheckinDuplicate = 9,
    ResolutionOpened = 10,
    ResolutionClosed = 11,
    VoteSubmitted = 12,
    VoteRejected = 13,
    VoteSuperseded = 14,
    ExportGenerated = 15,
    NotificationSent = 16,
    NotificationFailed = 17,
    ProxyGranted = 18,
    ProxyRevoked = 19
}

public enum UserRole
{
    SuperAdmin = 0,
    MeetingAdmin = 1,
    CheckinOperator = 2,
    VoteOperator = 3,
    Auditor = 4,
    Viewer = 5
}

public enum TicketTokenType
{
    CheckinPortal = 0,
    VotingPortal = 1
}

public enum ImportBatchStatus
{
    Pending = 0,
    Imported = 1,
    Frozen = 2,
    Failed = 3
}

public enum ProxyAuthorizationStatus
{
    Draft = 0,
    Active = 1,
    Revoked = 2,
    Expired = 3
}

public enum ProxyScope
{
    AttendanceAndVote = 0,
    AttendanceOnly = 1,
    VoteOnly = 2
}
