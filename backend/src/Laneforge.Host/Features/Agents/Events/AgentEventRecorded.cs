namespace Laneforge.Host.Features.Agents.Events;

internal sealed record AgentEventRecorded(AgentEventRecord Record) : IEvent;
