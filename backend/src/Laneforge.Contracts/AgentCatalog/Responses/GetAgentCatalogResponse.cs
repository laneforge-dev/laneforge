using Laneforge.Contracts.AgentCatalog.Models;

namespace Laneforge.Contracts.AgentCatalog.Responses;

public sealed record GetAgentCatalogResponse(IReadOnlyList<AgentCatalogEntryContract> Agents, AgentToolsContract Tools);
