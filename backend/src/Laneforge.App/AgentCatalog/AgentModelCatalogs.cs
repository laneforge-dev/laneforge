using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Catalog;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Abstraction.Settings;

namespace Laneforge.App.AgentCatalog;

[SingletonService]
internal sealed class AgentModelCatalogs(IRuntimeCaches caches, ISettings<AgentsSettings> agentSettings)
{
    public async Task<AgentModelsRead> GetAsync(IAgent agent, CancellationToken cancellationToken)
    {
        var key = Key(agent);
        if (caches.TryGet<AgentModelsKey, AgentModelCatalog>(key, out var cached))
        {
            return new AgentModelsRead(cached, false);
        }

        var loaded = await LoadAsync(agent, key, cancellationToken);
        return new AgentModelsRead(loaded ?? AgentModelCatalog.Unavailable, loaded is null);
    }

    public async Task<AgentModelsRead> RefreshAsync(IAgent agent, CancellationToken cancellationToken)
    {
        var key = Key(agent);
        caches.TryGet<AgentModelsKey, AgentModelCatalog>(key, out var previous);
        caches.Invalidate(key);
        if (await LoadAsync(agent, key, cancellationToken) is { } loaded)
        {
            return new AgentModelsRead(loaded, false);
        }

        if (previous is not null)
        {
            caches.Set(key, previous);
        }

        return new AgentModelsRead(previous ?? AgentModelCatalog.Unavailable, true);
    }

    private AgentModelsKey Key(IAgent agent) => new(agent.Descriptor.Id, agentSettings.Current.For(agent.Descriptor.Id));

    private async Task<AgentModelCatalog?> LoadAsync(IAgent agent, AgentModelsKey key, CancellationToken cancellationToken)
    {
        try
        {
            var catalog = await agent.Models.ListAsync(key.Settings, cancellationToken);
            if (!catalog.IsAvailable)
            {
                return null;
            }

            caches.Set(key, catalog);
            return catalog;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return null;
        }
    }
}
