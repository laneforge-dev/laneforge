namespace Laneforge.Host.Features.Agents.Events;

internal sealed record AgentSessionDeleted(Guid SessionId) : IEvent;
