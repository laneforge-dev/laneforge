using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.AgentCatalog;
using Laneforge.App.AgentCatalog;

namespace Laneforge.App.IntegrationTests.Sessions.Support;

internal sealed class ReadyAgents : IAgentAvailability
{
    public Task EnsureReadyAsync(AgentId agentId, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<AgentCondition> GetAsync(AgentId agentId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<AgentCondition> RecheckAsync(AgentId agentId, CancellationToken cancellationToken) => throw new NotSupportedException();
}
