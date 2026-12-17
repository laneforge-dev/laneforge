namespace Laneforge.Agents.Claude.Parsing;

internal static class ClaudeToolCategories
{
    public static AgentToolCategory Of(string toolName) => toolName switch
    {
        "Read" or "NotebookRead" => AgentToolCategory.Read,
        "Edit" or "MultiEdit" or "NotebookEdit" => AgentToolCategory.Edit,
        "Write" => AgentToolCategory.Write,
        "Bash" or "BashOutput" or "KillShell" => AgentToolCategory.Command,
        "Grep" or "Glob" or "LS" => AgentToolCategory.Search,
        "WebFetch" or "WebSearch" => AgentToolCategory.Web,
        "Task" or "Agent" => AgentToolCategory.Task,
        "ExitPlanMode" => AgentToolCategory.Plan,
        "AskUserQuestion" => AgentToolCategory.Question,
        _ when toolName.StartsWith("mcp__", StringComparison.Ordinal) => AgentToolCategory.Mcp,
        _ => AgentToolCategory.Other
    };

    public static bool IsFileWrite(string toolName) => toolName is "Edit" or "MultiEdit" or "Write" or "NotebookEdit";
}
