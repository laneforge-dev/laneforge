using Laneforge.Agents.Models.Identity;
using Laneforge.App.AgentCatalog;

namespace Laneforge.App.Abstraction.AgentCatalog;

internal interface IAgentAvailability
{
    Task EnsureReadyAsync(AgentId agentId, CancellationToken cancellationToken);
    Task<AgentCondition> GetAsync(AgentId agentId, CancellationToken cancellationToken);
    Task<AgentCondition> RecheckAsync(AgentId agentId, CancellationToken cancellationToken);
}
