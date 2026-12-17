namespace Laneforge.Agents.Codex.Parsing;

internal static class CodexToolCategories
{
    public static AgentToolCategory Of(string toolName) => toolName switch
    {
        "commandExecution" => AgentToolCategory.Command,
        "fileChange" => AgentToolCategory.Edit,
        "imageView" => AgentToolCategory.Read,
        "webSearch" => AgentToolCategory.Web,
        "exec_command" or "shell" or "local_shell" => AgentToolCategory.Command,
        "apply_patch" => AgentToolCategory.Edit,
        "update_plan" => AgentToolCategory.Plan,
        _ when toolName.StartsWith("mcp__", StringComparison.Ordinal) => AgentToolCategory.Mcp,
        _ => AgentToolCategory.Other
    };
}
