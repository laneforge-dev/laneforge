using Laneforge.Contracts.AgentCatalog.Models;
using Mediator;

namespace Laneforge.App.AgentCatalog.Check;

public sealed record CheckAgentReadinessCommand(string AgentId) : ICommand<AgentCatalogEntryContract>;
