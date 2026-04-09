namespace ShareholderVoting.Api.Contracts;

public sealed record WorkflowStateMachineResponse(
    string Aggregate,
    IReadOnlyCollection<WorkflowStateDescriptor> States);

public sealed record WorkflowStateDescriptor(
    string State,
    string Meaning,
    IReadOnlyCollection<string> AllowedNextStates,
    IReadOnlyCollection<string> BlockedNextStates);
