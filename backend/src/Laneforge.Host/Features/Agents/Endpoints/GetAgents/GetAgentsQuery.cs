namespace Laneforge.Host.Features.Agents.Endpoints.GetAgents;

internal sealed record GetAgentsQuery : IQuery<IReadOnlyList<AgentSessionContract>>;
