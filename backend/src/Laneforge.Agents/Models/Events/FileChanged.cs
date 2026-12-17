namespace Laneforge.Agents.Models.Events;

public sealed record FileChanged(string FilePath, string? ToolUseId) : AgentEvent;
