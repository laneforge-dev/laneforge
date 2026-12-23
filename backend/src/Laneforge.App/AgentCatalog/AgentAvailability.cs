using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Installation;
using Laneforge.App.Abstraction.AgentCatalog;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Mappers;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Executables;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Events;

namespace Laneforge.App.AgentCatalog;

[SingletonService(typeof(IAgentAvailability))]
internal sealed class AgentAvailability(IAgentFactory agents, ISettings<AgentsSettings> settings, IExecutableLocator executables, IRuntimeCaches caches, IClientEventPublisher events) : IAgentAvailability
{
    public async Task EnsureReadyAsync(AgentId agentId, CancellationToken cancellationToken)
    {
        var agent = agents.Get(agentId);
        var key = Key(agentId);
        var readiness = await agent.Installation.InspectAsync(key.Settings, cancellationToken);
        if (!readiness.IsUsable)
        {
            var condition = new AgentCondition(readiness, readiness.Hooks ?? await agent.Hooks.InspectAsync(key.Settings, cancellationToken));
            caches.Set(key, condition);
            events.Publish(new AgentAvailabilityChangedEvent(Mapper.Map(agent.Descriptor, condition)));
            throw new AgentUnavailableException(readiness);
        }

        if (readiness.Hooks is { } hooks)
        {
            caches.Set(key, new AgentCondition(readiness, hooks));
        }
        else
        {
            caches.Invalidate(key);
        }
    }

    public async Task<AgentCondition> GetAsync(AgentId agentId, CancellationToken cancellationToken) =>
        await caches.GetOrCreateAsync(
            Key(agentId),
            agents.Get(agentId),
            static (key, agent, token) => InspectAsync(agent, key.Settings, token),
            cancellationToken);

    public Task<AgentCondition> RecheckAsync(AgentId agentId, CancellationToken cancellationToken)
    {
        executables.Invalidate(agents.Get(agentId).Descriptor.ExecutableName);
        caches.Invalidate(Key(agentId));
        return GetAsync(agentId, cancellationToken);
    }

    private AgentReadinessKey Key(AgentId agentId) => new(agentId, settings.Current.For(agentId));

    private static async Task<AgentCondition> InspectAsync(IAgent agent, AgentSettings settings, CancellationToken cancellationToken)
    {
        var readiness = await agent.Installation.InspectAsync(settings, cancellationToken);
        return new AgentCondition(readiness, readiness.Hooks ?? await agent.Hooks.InspectAsync(settings, cancellationToken));
    }
}
