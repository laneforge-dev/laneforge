using Laneforge.Agents.Models.Identity;
using Laneforge.Contracts.AgentCatalog.Models;
using Mediator;

namespace Laneforge.App.AgentCatalog.RemoveHooks;

internal sealed class RemoveAgentHooksHandler(AgentHookChanges hooks) : ICommandHandler<RemoveAgentHooksCommand, AgentCatalogEntryContract>
{
    public async ValueTask<AgentCatalogEntryContract> Handle(RemoveAgentHooksCommand command, CancellationToken cancellationToken) =>
        await hooks.RemoveAsync(new AgentId(command.AgentId), cancellationToken);
}
