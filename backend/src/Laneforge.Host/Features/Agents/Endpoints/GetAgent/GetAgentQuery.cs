namespace Laneforge.Host.Features.Agents.Endpoints.GetAgent;

internal sealed record GetAgentQuery(Guid AgentId) : IQuery<AgentSessionContract>;
