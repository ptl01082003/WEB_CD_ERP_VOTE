using ShareholderVoting.Api.Models;

namespace ShareholderVoting.Api.Data;

// Ban in-memory de he thong chay ngay duoc.
// Ve sau co the doi sang repository doc tu SQL ma khong can sua UI hay endpoint.
public sealed class InMemorySnapshotRepository : ISnapshotRepository
{
    public IReadOnlyList<Shareholder> GetShareholders(string meetingCode)
    {
        return SeedData.Shareholders();
    }

    public IReadOnlyList<Resolution> GetResolutions(string meetingCode)
    {
        return SeedData.Resolutions();
    }
}
