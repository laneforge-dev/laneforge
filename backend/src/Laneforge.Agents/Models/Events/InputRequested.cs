namespace Laneforge.Agents.Models.Events;

public sealed record InputRequested(PendingInputRequest Request) : AgentEvent;
