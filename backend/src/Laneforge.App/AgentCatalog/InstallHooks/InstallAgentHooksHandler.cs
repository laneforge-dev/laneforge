using Laneforge.Agents.Models.Identity;
using Laneforge.Contracts.AgentCatalog.Models;
using Mediator;

namespace Laneforge.App.AgentCatalog.InstallHooks;

internal sealed class InstallAgentHooksHandler(AgentHookChanges hooks) : ICommandHandler<InstallAgentHooksCommand, AgentCatalogEntryContract>
{
    public async ValueTask<AgentCatalogEntryContract> Handle(InstallAgentHooksCommand command, CancellationToken cancellationToken) =>
        await hooks.InstallAsync(new AgentId(command.AgentId), cancellationToken);
}
