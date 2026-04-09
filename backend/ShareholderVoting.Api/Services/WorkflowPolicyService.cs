using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Services;

public sealed class WorkflowPolicyService
{
    private static readonly IReadOnlyDictionary<MeetingStatus, IReadOnlyCollection<MeetingStatus>> MeetingTransitions =
        new Dictionary<MeetingStatus, IReadOnlyCollection<MeetingStatus>>
        {
            [MeetingStatus.Draft] = [MeetingStatus.SnapshotFrozen, MeetingStatus.Cancelled],
            [MeetingStatus.SnapshotFrozen] = [MeetingStatus.CheckinOpen, MeetingStatus.Cancelled],
            [MeetingStatus.CheckinOpen] = [MeetingStatus.CheckinClosed, MeetingStatus.VotingInProgress, MeetingStatus.Cancelled],
            [MeetingStatus.CheckinClosed] = [MeetingStatus.VotingInProgress, MeetingStatus.Cancelled],
            [MeetingStatus.VotingInProgress] = [MeetingStatus.Completed, MeetingStatus.Cancelled],
            [MeetingStatus.Completed] = [],
            [MeetingStatus.Cancelled] = []
        };

    private static readonly IReadOnlyDictionary<ResolutionStatus, IReadOnlyCollection<ResolutionStatus>> ResolutionTransitions =
        new Dictionary<ResolutionStatus, IReadOnlyCollection<ResolutionStatus>>
        {
            [ResolutionStatus.Draft] = [ResolutionStatus.Open, ResolutionStatus.Cancelled],
            [ResolutionStatus.Open] = [ResolutionStatus.Closed, ResolutionStatus.Cancelled],
            [ResolutionStatus.Closed] = [ResolutionStatus.Finalized, ResolutionStatus.Open, ResolutionStatus.Cancelled],
            [ResolutionStatus.Finalized] = [],
            [ResolutionStatus.Cancelled] = []
        };

    private static readonly IReadOnlyDictionary<TicketStatus, IReadOnlyCollection<TicketStatus>> TicketTransitions =
        new Dictionary<TicketStatus, IReadOnlyCollection<TicketStatus>>
        {
            [TicketStatus.New] = [TicketStatus.CheckedIn, TicketStatus.ApprovedForVote, TicketStatus.Expired, TicketStatus.Revoked],
            [TicketStatus.CheckedIn] = [TicketStatus.ApprovedForVote, TicketStatus.Expired, TicketStatus.Revoked],
            [TicketStatus.ApprovedForVote] = [TicketStatus.Voted, TicketStatus.Expired, TicketStatus.Revoked],
            [TicketStatus.Voted] = [TicketStatus.ApprovedForVote, TicketStatus.Expired, TicketStatus.Revoked],
            [TicketStatus.Expired] = [],
            [TicketStatus.Revoked] = []
        };

    public void EnsureMeetingTransitionAllowed(MeetingStatus current, MeetingStatus next)
    {
        if (!IsAllowed(MeetingTransitions, current, next))
        {
            throw new AppException("MEETING_INVALID_STATE_TRANSITION", $"Cannot move meeting from {current} to {next}.", StatusCodes.Status409Conflict);
        }
    }

    public void EnsureResolutionTransitionAllowed(ResolutionStatus current, ResolutionStatus next)
    {
        if (!IsAllowed(ResolutionTransitions, current, next))
        {
            throw new AppException("RESOLUTION_INVALID_STATE_TRANSITION", $"Cannot move resolution from {current} to {next}.", StatusCodes.Status409Conflict);
        }
    }

    public void EnsureTicketTransitionAllowed(TicketStatus current, TicketStatus next)
    {
        if (!IsAllowed(TicketTransitions, current, next))
        {
            throw new AppException("TICKET_INVALID_STATE_TRANSITION", $"Cannot move ticket from {current} to {next}.", StatusCodes.Status409Conflict);
        }
    }

    public IReadOnlyCollection<WorkflowStateMachineResponse> Describe()
    {
        return
        [
            Describe("MeetingStatus", MeetingTransitions, GetMeetingMeaning),
            Describe("ResolutionStatus", ResolutionTransitions, GetResolutionMeaning),
            Describe("TicketStatus", TicketTransitions, GetTicketMeaning)
        ];
    }

    private static WorkflowStateMachineResponse Describe<TEnum>(
        string aggregate,
        IReadOnlyDictionary<TEnum, IReadOnlyCollection<TEnum>> transitions,
        Func<TEnum, string> meaning)
        where TEnum : struct, Enum
    {
        var allStates = Enum.GetNames<TEnum>();
        var states = transitions
            .Select(pair => new WorkflowStateDescriptor(
                pair.Key.ToString(),
                meaning(pair.Key),
                pair.Value.Select(x => x.ToString()).ToList(),
                allStates.Except(pair.Value.Select(x => x.ToString())).Where(x => x != pair.Key.ToString()).ToList()))
            .ToList();

        return new WorkflowStateMachineResponse(aggregate, states);
    }

    private static bool IsAllowed<TEnum>(IReadOnlyDictionary<TEnum, IReadOnlyCollection<TEnum>> transitions, TEnum current, TEnum next)
        where TEnum : struct, Enum
    {
        if (EqualityComparer<TEnum>.Default.Equals(current, next))
        {
            return true;
        }

        return transitions.TryGetValue(current, out var allowed) && allowed.Contains(next);
    }

    private static string GetMeetingMeaning(MeetingStatus status) => status switch
    {
        MeetingStatus.Draft => "Meeting has been created but shareholder snapshot is not frozen yet.",
        MeetingStatus.SnapshotFrozen => "Snapshot is frozen and tickets can be generated safely.",
        MeetingStatus.CheckinOpen => "BTC can scan QR and accept attendance check-in.",
        MeetingStatus.CheckinClosed => "Check-in has stopped; voting may still start.",
        MeetingStatus.VotingInProgress => "At least one resolution is open for voting.",
        MeetingStatus.Completed => "Meeting lifecycle is completed and only read/export operations remain.",
        _ => "Meeting has been cancelled and no further operational transitions are allowed."
    };

    private static string GetResolutionMeaning(ResolutionStatus status) => status switch
    {
        ResolutionStatus.Draft => "Resolution exists but is not yet open for shareholder voting.",
        ResolutionStatus.Open => "Resolution is actively accepting votes.",
        ResolutionStatus.Closed => "Voting is stopped and aggregates can be reviewed or finalized.",
        ResolutionStatus.Finalized => "Result is frozen for reporting/export.",
        _ => "Resolution has been cancelled and must reject further votes."
    };

    private static string GetTicketMeaning(TicketStatus status) => status switch
    {
        TicketStatus.New => "Ticket has been issued but shareholder has not checked in.",
        TicketStatus.CheckedIn => "Ticket has been checked in but not yet approved for voting.",
        TicketStatus.ApprovedForVote => "Ticket is allowed to access voting endpoints.",
        TicketStatus.Voted => "Ticket has already submitted at least one vote round.",
        TicketStatus.Expired => "Ticket is no longer valid because expiry has passed.",
        _ => "Ticket is revoked and must be rejected by portal/check-in."
    };
}
