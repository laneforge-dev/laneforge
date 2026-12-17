using Laneforge.Contracts.AgentCatalog.Responses;
using Mediator;

namespace Laneforge.App.AgentCatalog.Get;

public sealed record GetAgentCatalogQuery() : IQuery<GetAgentCatalogResponse>;
