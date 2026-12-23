using Laneforge.Agents.Common.Media;

namespace Laneforge.Agents.Models.PendingInputs;

public static class PendingInputTitles
{
    public static string Of(PendingInputAction action, string? toolName, string? subject) => action switch
    {
        PendingInputAction.RunCommand => "Run a command",
        PendingInputAction.EditFile => $"Edit {FileName(subject)}",
        PendingInputAction.WriteFile => $"Write {FileName(subject)}",
        PendingInputAction.ApplyFileChanges => "Apply file changes",
        PendingInputAction.FetchPage => "Fetch a web page",
        PendingInputAction.SearchWeb => "Search the web",
        PendingInputAction.AnswerQuestions => subject ?? "Answer the questions",
        PendingInputAction.ReviewPlan => "Review the plan",
        PendingInputAction.ProvideServerInput => "MCP server needs input",
        _ when subject is { Length: > 0 } && SharedMediaResults.IsOwnShareFileTool(toolName) => $"Share {FileName(subject)}",
        _ => $"Use {toolName ?? "a tool"}"
    };

    private static string FileName(string? path) => path is { Length: > 0 } ? Path.GetFileName(path) : "a file";
}
