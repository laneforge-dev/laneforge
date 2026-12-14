namespace Laneforge.Agents.Models.Events;

public sealed record ErrorRaised(string Text) : AgentEvent;
