using Laneforge.Contracts.AgentCatalog.Models;
using Mediator;

namespace Laneforge.App.AgentCatalog.InstallHooks;

public sealed record InstallAgentHooksCommand(string AgentId) : ICommand<AgentCatalogEntryContract>;
