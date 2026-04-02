using ShareholderVoting.Api.Models;

namespace ShareholderVoting.Api.Data;

// Interface nay la diem cam de thay mock/in-memory bang SQL Server that.
// Khi anh bat dau noi DB, chi can viet class SqlSnapshotRepository va inject vao service.
public interface ISnapshotRepository
{
    IReadOnlyList<Shareholder> GetShareholders(string meetingCode);
    IReadOnlyList<Resolution> GetResolutions(string meetingCode);
}
