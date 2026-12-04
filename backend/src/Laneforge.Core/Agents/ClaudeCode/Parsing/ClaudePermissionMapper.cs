using System.Text.Json;
using Laneforge.Core.Agents.ClaudeCode.Protocol.Permissions;
using Laneforge.Core.Agents.Json;

namespace Laneforge.Core.Agents.ClaudeCode;

internal static class ClaudePermissionMapper
{
    public const string AskUserQuestionTool = "AskUserQuestion";
    public const string ExitPlanModeTool = "ExitPlanMode";

    public static PendingInputRequest ToRequest(string requestId, ClaudePermissionRequest request)
    {
        var toolName = request.ToolName ?? "unknown";
        var input = JsonLine.TryRead(request.Input, ClaudeCodeJsonContext.Default.ClaudePermissionToolInput)
                    ?? new ClaudePermissionToolInput();
        var kind = KindOf(toolName);
        var questions = kind == PendingInputKind.Question ? Questions(input) : [];
        var (title, detail) = Describe(toolName, input, questions);

        return new PendingInputRequest(
            requestId,
            kind,
            title,
            detail,
            request.DecisionReason ?? (detail == input.Description ? null : input.Description),
            toolName,
            request.ToolUseId,
            request.Input.ValueKind == JsonValueKind.Object ? request.Input.GetRawText() : null,
            kind == PendingInputKind.Approval && request.PermissionSuggestions is { ValueKind: JsonValueKind.Array } suggestions
                                              && suggestions.GetArrayLength() > 0,
            request.AgentId is { Length: > 0 })
        {
            Questions = questions
        };
    }

    public static PendingInputKind KindOf(string toolName) => toolName switch
    {
        AskUserQuestionTool => PendingInputKind.Question,
        ExitPlanModeTool => PendingInputKind.Plan,
        _ => PendingInputKind.Approval
    };

    private static (string Title, string? Detail) Describe(
        string toolName,
        ClaudePermissionToolInput input,
        IReadOnlyList<PendingInputQuestion> questions) => toolName switch
    {
        AskUserQuestionTool => (questions.Count == 1 ? questions[0].Question : $"{questions.Count} questions", null),
        ExitPlanModeTool => ("Review the plan", input.Plan),
        "Bash" => ("Run a command", input.Command),
        "Edit" or "MultiEdit" => ($"Edit {FileName(input.FilePath)}", input.FilePath),
        "Write" => ($"Write {FileName(input.FilePath)}", input.FilePath),
        "NotebookEdit" => ($"Edit {FileName(input.NotebookPath)}", input.NotebookPath),
        "WebFetch" => ("Fetch a web page", input.Url),
        "WebSearch" => ("Search the web", input.Query),
        _ => ($"Use {toolName}", input.Description)
    };

    private static string FileName(string? path) =>
        path is { Length: > 0 } ? Path.GetFileName(path) : "a file";

    private static List<PendingInputQuestion> Questions(ClaudePermissionToolInput input) =>
    [
        .. (input.Questions ?? [])
            .Where(question => question.Question is { Length: > 0 })
            .Select(question => new PendingInputQuestion(
                question.Question!,
                question.Header,
                question.MultiSelect == true,
                [
                    .. (question.Options ?? [])
                        .Where(option => option.Label is { Length: > 0 })
                        .Select(option => new PendingInputOption(option.Label!, option.Description))
                ]))
    ];
}
