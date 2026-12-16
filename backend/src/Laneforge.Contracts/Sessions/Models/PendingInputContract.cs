namespace Laneforge.Contracts.Sessions.Models;

public sealed record PendingInputContract(
    Guid Id,
    Guid SessionId,
    Guid LaneId,
    PendingInputKindContract Kind,
    PendingInputSourceContract Source,
    PendingInputStatusContract Status,
    PendingInputActionContract Action,
    string Title,
    string? Detail,
    string? Reason,
    string? WorkingDirectory,
    string? ToolName,
    string? ToolUseId,
    string? ToolInput,
    IReadOnlyList<PendingInputQuestionContract> Questions,
    bool CanAllowForSession,
    bool IsSubagent,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ResolvedAt,
    PendingInputDecisionContract? Decision);
