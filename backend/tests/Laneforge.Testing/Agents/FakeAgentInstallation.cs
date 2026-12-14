using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Installation;

namespace Laneforge.Testing.Agents;

public sealed class FakeAgentInstallation(AgentId agent) : IAgentInstallation
{
    private AgentReadiness _readiness = new(agent, AgentReadinessState.Ready, null, "Ready.", null, null, null, [], DateTimeOffset.UnixEpoch);

    public FakeAgentInstallation Returns(AgentReadiness readiness)
    {
        _readiness = readiness;
        return this;
    }

    public Task<AgentReadiness> InspectAsync(AgentSettings settings, CancellationToken cancellationToken) => Task.FromResult(_readiness);
}
