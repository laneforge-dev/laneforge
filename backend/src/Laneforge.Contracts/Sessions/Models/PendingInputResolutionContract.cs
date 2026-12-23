namespace Laneforge.Contracts.Sessions.Models;

public sealed record PendingInputResolutionContract(
    PendingInputKindContract Kind,
    PendingInputActionContract Action,
    string? ToolName,
    string? Subject,
    PendingInputDecisionContract? Decision,
    string? Message,
    string? PlanMode,
    IReadOnlyDictionary<string, string>? Answers);
