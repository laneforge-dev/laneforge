using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.AgentCatalog;
using Laneforge.App.Settings;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;

namespace Laneforge.App.AgentCatalog;

[SingletonService(typeof(IAgentAvailability))]
internal sealed class AgentAvailability(IAgentFactory agents, ISettings<AgentsSettings> settings) : IAgentAvailability
{
    public async Task EnsureReadyAsync(AgentId agentId, CancellationToken cancellationToken)
    {
        var agent = agents.Get(agentId);
        var readiness = await agent.Installation.InspectAsync(settings.Current.For(agentId), cancellationToken);
        if (!readiness.IsUsable)
        {
            throw new AgentUnavailableException(readiness);
        }
    }
}
