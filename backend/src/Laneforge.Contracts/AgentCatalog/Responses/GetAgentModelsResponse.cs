using Laneforge.Contracts.AgentCatalog.Models;

namespace Laneforge.Contracts.AgentCatalog.Responses;

public sealed record GetAgentModelsResponse(IReadOnlyList<AgentModelsContract> Agents, IReadOnlyList<string> FailedAgents);
