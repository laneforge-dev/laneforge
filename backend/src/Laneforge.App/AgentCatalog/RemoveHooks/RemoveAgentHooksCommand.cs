using Laneforge.Contracts.AgentCatalog.Models;
using Mediator;

namespace Laneforge.App.AgentCatalog.RemoveHooks;

public sealed record RemoveAgentHooksCommand(string AgentId) : ICommand<AgentCatalogEntryContract>;
