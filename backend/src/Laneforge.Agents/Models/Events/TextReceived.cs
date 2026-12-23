namespace Laneforge.Agents.Models.Events;

public sealed record TextReceived(string Text, IReadOnlyList<AgentMediaCapture> Media) : AgentEvent;
