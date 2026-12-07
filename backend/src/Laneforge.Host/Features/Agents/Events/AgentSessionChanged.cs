namespace Laneforge.Host.Features.Agents.Events;

internal sealed record AgentSessionChanged(AgentSession Session) : IEvent;
