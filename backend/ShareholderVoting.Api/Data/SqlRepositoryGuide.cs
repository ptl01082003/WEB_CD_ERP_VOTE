namespace ShareholderVoting.Api.Data;

// File nay giu chu thich ky thuat ngay trong code de anh nhin la biet cach doi sang SQL.
// Khong chua logic runtime, chi la "guide in code".
public static class SqlRepositoryGuide
{
    public const string Notes = """
        1. Tao SqlSnapshotRepository su dung Dapper hoac ADO.NET.
        2. Doc danh sach co dong tu voting.ShareholderSnapshots.
        3. Doc nghi quyet va option tu voting.Resolutions + voting.ResolutionOptions.
        4. Check-in ghi vao voting.CheckInTickets + voting.AuditLogs.
        5. Vote ghi vao voting.Votes + voting.VoteSelections + voting.AuditLogs.
        6. SignalR chi la kenh day dashboard; source of truth van la SQL.
        """;
}
