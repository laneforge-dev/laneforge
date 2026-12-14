using Laneforge.Agents.Models.Identity;

namespace Laneforge.App.Abstraction.AgentCatalog;

internal interface IAgentAvailability
{
    Task EnsureReadyAsync(AgentId agentId, CancellationToken cancellationToken);
}
