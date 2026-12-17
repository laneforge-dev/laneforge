using Laneforge.Agents.Abstraction;
using Laneforge.App.Abstraction.Jobs;

namespace Laneforge.App.AgentCatalog;

internal sealed class AgentReadinessRefresher(IAgentFactory agents, AgentCatalogUpdates updates) : IJobService
{
    public Task RunAsync(CancellationToken cancellationToken) =>
        Task.WhenAll(agents.All.Select(agent => updates.RecheckAsync(agent, cancellationToken)));
}
