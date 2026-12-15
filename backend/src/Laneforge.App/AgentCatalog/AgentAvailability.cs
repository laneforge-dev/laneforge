using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Installation;
using Laneforge.App.Abstraction.AgentCatalog;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Common.Runtime;

namespace Laneforge.App.AgentCatalog;

[SingletonService(typeof(IAgentAvailability))]
internal sealed class AgentAvailability(IAgentFactory agents, ISettings<AgentsSettings> settings, IRuntimeFactory runtime) : IAgentAvailability
{
    public static readonly TimeSpan ReadinessLifetime = TimeSpan.FromMinutes(5);

    private readonly IRuntimeCache<AgentReadinessKey, AgentReadiness> _readiness =
        runtime.CreateCache<AgentReadinessKey, AgentReadiness>(new RuntimeCacheOptions("agents.readiness") { Lifetime = ReadinessLifetime });

    public async Task EnsureReadyAsync(AgentId agentId, CancellationToken cancellationToken)
    {
        var agent = agents.Get(agentId);
        var agentSettings = settings.Current.For(agentId);
        var readiness = await agent.Installation.InspectAsync(agentSettings, cancellationToken);
        _readiness.Set(new AgentReadinessKey(agentId, agentSettings), readiness);
        if (!readiness.IsUsable)
        {
            throw new AgentUnavailableException(readiness);
        }
    }

    public async Task<AgentReadiness> GetAsync(AgentId agentId, CancellationToken cancellationToken)
    {
        var agent = agents.Get(agentId);
        var key = new AgentReadinessKey(agentId, settings.Current.For(agentId));
        return await _readiness.GetOrCreateAsync(
            key,
            agent,
            static (readinessKey, target, token) => target.Installation.InspectAsync(readinessKey.Settings, token),
            cancellationToken);
    }
}
