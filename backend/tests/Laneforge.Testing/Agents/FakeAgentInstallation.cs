using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Installation;
using Laneforge.Testing.Texts;

namespace Laneforge.Testing.Agents;

public sealed class FakeAgentInstallation(AgentId agent) : IAgentInstallation
{
    private AgentReadiness _readiness = new(agent, AgentReadinessState.Ready, null, TestText.Of("Ready."), null, null, null, [], DateTimeOffset.UnixEpoch);
    private int _inspections;

    public int Inspections => Volatile.Read(ref _inspections);

    public FakeAgentInstallation Returns(AgentReadiness readiness)
    {
        Volatile.Write(ref _readiness, readiness);
        return this;
    }

    public Task<AgentReadiness> InspectAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _inspections);
        return Task.FromResult(Volatile.Read(ref _readiness));
    }
}
