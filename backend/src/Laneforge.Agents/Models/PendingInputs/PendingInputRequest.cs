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
    public string? Subject => Action == PendingInputAction.AnswerQuestions && Questions.Count == 1 ? Questions[0].Question : Detail;
}
