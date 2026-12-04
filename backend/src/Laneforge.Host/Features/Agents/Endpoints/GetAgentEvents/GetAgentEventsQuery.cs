namespace Laneforge.Host.Features.Agents.Endpoints.GetAgentEvents;

internal sealed record GetAgentEventsQuery(Guid AgentId, long? After, long? Before, int Limit)
    : IQuery<IReadOnlyList<AgentEventContract>>;
