using Laneforge.Contracts.AgentCatalog.Responses;
using Mediator;

namespace Laneforge.App.AgentCatalog.ListModels;

public sealed record GetAgentModelsQuery() : IQuery<GetAgentModelsResponse>;
