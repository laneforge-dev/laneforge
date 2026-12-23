using System.Text.Json.Serialization;

namespace Laneforge.Agents.Models.PendingInputs;

public sealed record PendingInputRequest(
    string RequestId,
    PendingInputKind Kind,
    PendingInputAction Action,
    string? Detail,
    string? Reason,
    string? WorkingDirectory,
    string? ToolName,
    string? ToolUseId,
    string? ToolInput,
    bool CanAllowForSession,
    bool IsSubagent,
    IReadOnlyList<PendingInputQuestion> Questions)
{
    [JsonIgnore]
    public bool CanAllowWholeTool { get; init; }

    [JsonIgnore]
    public string? Subject => Action == PendingInputAction.AnswerQuestions && Questions.Count == 1 ? Questions[0].Question : Detail;

    public bool IsCoveredBySessionGrantOf(PendingInputRequest granted) =>
        Kind == PendingInputKind.Approval
        && granted.Kind == PendingInputKind.Approval
        && CanAllowForSession
        && Action == granted.Action
        && string.Equals(ToolName, granted.ToolName, StringComparison.Ordinal)
        && string.Equals(Reason, granted.Reason, StringComparison.Ordinal)
        && (CanAllowWholeTool && granted.CanAllowWholeTool || IsSameCommand(granted));

    private bool IsSameCommand(PendingInputRequest other) =>
        Action == PendingInputAction.RunCommand
        && Detail is { Length: > 0 }
        && string.Equals(Detail, other.Detail, StringComparison.Ordinal)
        && string.Equals(WorkingDirectory, other.WorkingDirectory, StringComparison.Ordinal);
}
