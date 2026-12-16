using Laneforge.Agents.Abstraction;
using Laneforge.App.Abstraction.AgentCatalog;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Mappers;
using Laneforge.Contracts.AgentCatalog.Models;
using Laneforge.Contracts.Events;

namespace Laneforge.App.AgentCatalog;

[SingletonService]
internal sealed class AgentCatalogUpdates(IAgentAvailability availability, IClientEventPublisher events)
{
    public async Task<AgentCatalogEntryContract> RecheckAsync(IAgent agent, CancellationToken cancellationToken)
    {
        var entry = Mapper.Map(agent.Descriptor, await availability.RecheckAsync(agent.Descriptor.Id, cancellationToken));
        events.Publish(new AgentAvailabilityChangedEvent(entry));
        return entry;
    }
}
