using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.AgentCatalog.Models;

namespace Laneforge.App.AgentCatalog;

[SingletonService]
internal sealed class AgentHookChanges(
    IAgentFactory agents,
    ISettings<AgentsSettings> settings,
    AgentCatalogUpdates updates,
    IRuntimeLocks locks)
{
    public Task<AgentCatalogEntryContract> InstallAsync(AgentId agentId, CancellationToken cancellationToken) =>
        ChangeAsync(agentId, static (agent, values, token) => agent.Hooks.InstallAsync(values, token), cancellationToken);

    public Task<AgentCatalogEntryContract> RemoveAsync(AgentId agentId, CancellationToken cancellationToken) =>
        ChangeAsync(agentId, static (agent, values, token) => agent.Hooks.RemoveAsync(values, token), cancellationToken);

    private async Task<AgentCatalogEntryContract> ChangeAsync(AgentId agentId, Func<IAgent, AgentSettings, CancellationToken, Task> change, CancellationToken cancellationToken)
    {
        var agent = agents.Get(agentId);
        using var lease = await locks.AcquireAsync(new AgentHooksLock(agentId), cancellationToken);
        try
        {
            await change(agent, settings.Current.For(agentId), cancellationToken);
        }
        catch (LaneforgeException)
        {
            await updates.RecheckAsync(agent, cancellationToken);
            throw;
        }

        return await updates.RecheckAsync(agent, cancellationToken);
    }
}
