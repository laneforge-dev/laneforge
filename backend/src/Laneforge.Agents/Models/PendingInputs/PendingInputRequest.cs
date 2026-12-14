namespace Laneforge.Agents.Models.PendingInputs;

public sealed record PendingInputRequest(
    string RequestId,
    PendingInputKind Kind,
    string Title,
    string? Detail,
    string? Reason,
    string? ToolName,
    string? ToolUseId,
    string? ToolInput,
    bool CanAllowForSession,
    bool IsSubagent,
    IReadOnlyList<PendingInputQuestion> Questions);
