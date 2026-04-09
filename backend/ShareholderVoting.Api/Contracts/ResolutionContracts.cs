using System.ComponentModel.DataAnnotations;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Contracts;

public sealed class CreateResolutionRequest
{
    [Required, StringLength(50)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Range(1, 1000)]
    public int DisplayOrder { get; set; } = 1;

    [Required]
    public VoteType VoteType { get; set; } = VoteType.SingleChoice;

    public int? MinSelections { get; set; }
    public int? MaxSelections { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal? ThresholdPercent { get; set; }

    [Required]
    public DenominatorRule DenominatorRule { get; set; } = DenominatorRule.PresentShares;

    public bool AllowRevote { get; set; }

    [MinLength(2)]
    public List<ResolutionOptionRequest> Options { get; set; } = [];
}

public sealed class ResolutionOptionRequest
{
    [Required, StringLength(50)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string Label { get; set; } = string.Empty;

    [Range(1, 1000)]
    public int DisplayOrder { get; set; }

    public bool CountsAsAbstain { get; set; }
    public bool CountsAsAgainst { get; set; }
}

public sealed class UpdateResolutionStatusRequest
{
    [Required]
    public ResolutionStatus Status { get; set; }
}

public sealed record ResolutionOptionResponse(
    long Id,
    string Code,
    string Label,
    int DisplayOrder,
    bool CountsAsAbstain,
    bool CountsAsAgainst,
    bool IsActive);

public sealed record ResolutionResponse(
    long Id,
    long MeetingId,
    string Code,
    string Title,
    string? Description,
    int DisplayOrder,
    ResolutionStatus Status,
    VoteType VoteType,
    int? MinSelections,
    int? MaxSelections,
    decimal? ThresholdPercent,
    DenominatorRule DenominatorRule,
    bool AllowRevote,
    DateTime? OpenedAtUtc,
    DateTime? ClosedAtUtc,
    IReadOnlyCollection<ResolutionOptionResponse> Options);

public sealed record ResolutionAggregateOptionDto(
    long ResolutionOptionId,
    string Code,
    string Label,
    bool CountsAsAbstain,
    bool CountsAsAgainst,
    int VoteCount,
    decimal AggregatedWeight,
    decimal Percent);

public sealed record ResolutionResultResponse(
    long ResolutionId,
    string ResolutionCode,
    string ResolutionTitle,
    ResolutionStatus Status,
    decimal DenominatorWeight,
    decimal? ThresholdPercent,
    bool Passed,
    IReadOnlyCollection<ResolutionAggregateOptionDto> Options,
    DateTime GeneratedAtUtc);
