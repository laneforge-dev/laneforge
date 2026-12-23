namespace Laneforge.Agents.Models.Events;

public sealed record StatusChanged(AgentStatus Status, string? ExternalSessionId, string? Text) : AgentEvent;
