namespace Laneforge.Contracts.Sessions.Models;

public enum AgentEventKindContract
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
    Interrupted
}
