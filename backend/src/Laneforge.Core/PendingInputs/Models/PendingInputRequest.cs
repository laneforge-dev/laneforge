namespace Laneforge.Core.PendingInputs.Models;

internal sealed record PendingInputRequest(
    string RequestId,
    PendingInputKind Kind,
    string Title,
    string? Detail = null,
    string? Reason = null,
    string? ToolName = null,
    string? ToolUseId = null,
    string? ToolInput = null,
    bool CanAllowForSession = false,
    bool IsSubagent = false)
{
    public IReadOnlyList<PendingInputQuestion> Questions { get; init; } = [];
}
