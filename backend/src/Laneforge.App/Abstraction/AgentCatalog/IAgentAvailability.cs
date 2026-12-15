using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Installation;

namespace Laneforge.App.Abstraction.AgentCatalog;

internal interface IAgentAvailability
{
    Task EnsureReadyAsync(AgentId agentId, CancellationToken cancellationToken);

    Task<AgentReadiness> GetAsync(AgentId agentId, CancellationToken cancellationToken);
}
