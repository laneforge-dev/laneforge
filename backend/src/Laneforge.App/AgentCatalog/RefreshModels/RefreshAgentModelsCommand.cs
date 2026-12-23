using Laneforge.Contracts.AgentCatalog.Responses;
using Mediator;

namespace Laneforge.App.AgentCatalog.RefreshModels;

public sealed record RefreshAgentModelsCommand() : ICommand<GetAgentModelsResponse>;
