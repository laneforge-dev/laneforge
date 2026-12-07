namespace Laneforge.Core.Agents.Models;

internal static class AgentEventKindText
{
    public static string ToText(AgentEventKind kind) => kind switch
    {
        AgentEventKind.Prompt => "prompt",
        AgentEventKind.Text => "text",
        AgentEventKind.Thinking => "thinking",
        AgentEventKind.ToolUse => "toolUse",
        AgentEventKind.ToolResult => "toolResult",
        AgentEventKind.FileChange => "fileChange",
        AgentEventKind.Status => "status",
        AgentEventKind.Usage => "usage",
        AgentEventKind.Error => "error",
        AgentEventKind.Cleared => "cleared",
        AgentEventKind.ModeChanged => "modeChanged",
        AgentEventKind.Retry => "retry",
        AgentEventKind.InputRequested => "inputRequested",
        AgentEventKind.InputCancelled => "inputCancelled",
        AgentEventKind.InputResolved => "inputResolved",
        AgentEventKind.UsageLimits => "usageLimits",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };
}
