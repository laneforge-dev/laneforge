namespace Laneforge.Agents.Models.Events;

public sealed record ThinkingReceived(string Text) : AgentEvent;
