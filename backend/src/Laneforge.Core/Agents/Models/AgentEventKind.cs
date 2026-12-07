namespace Laneforge.Core.Agents.Models;

internal enum AgentEventKind
{
    Prompt,
    Text,
    Thinking,
    ToolUse,
    ToolResult,
    FileChange,
    Status,
    Usage,
    Error,
    Cleared,
    ModeChanged,
    Retry,
    InputRequested,
    InputCancelled,
    InputResolved,
    UsageLimits
}
