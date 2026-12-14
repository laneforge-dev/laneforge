namespace Laneforge.Agents.Models.Events;

public sealed record InputClosed(string RequestId, PendingInputStatus Status) : AgentEvent;
