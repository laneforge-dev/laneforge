using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;
using Laneforge.Contracts.AgentCatalog.Models;
using Mediator;

namespace Laneforge.App.AgentCatalog.Check;

internal sealed class CheckAgentReadinessHandler(IAgentFactory agents, AgentCatalogUpdates updates) : ICommandHandler<CheckAgentReadinessCommand, AgentCatalogEntryContract>
{
    public async ValueTask<AgentCatalogEntryContract> Handle(CheckAgentReadinessCommand command, CancellationToken cancellationToken) =>
        await updates.RecheckAsync(agents.Get(new AgentId(command.AgentId)), cancellationToken);
}
