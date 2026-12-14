namespace Laneforge.Agents.Models.Events;

public sealed record ToolStarted(AgentToolCall Call) : AgentEvent;
