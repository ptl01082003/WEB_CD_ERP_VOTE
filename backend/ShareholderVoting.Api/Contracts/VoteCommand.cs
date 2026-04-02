namespace ShareholderVoting.Api.Contracts;

public sealed class VoteCommand
{
    public string ShareholderCode { get; init; } = string.Empty;
    public string ResolutionId { get; init; } = string.Empty;
    public IReadOnlyList<string> SelectedOptions { get; init; } = Array.Empty<string>();
}
