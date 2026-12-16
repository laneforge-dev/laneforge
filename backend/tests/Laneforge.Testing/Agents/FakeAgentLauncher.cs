using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Launcher;

namespace Laneforge.Testing.Agents;

public sealed class FakeAgentLauncher(AgentId agent) : IAgentLauncher
{
    private readonly List<AgentLaunchRequest> _requests = [];
    private readonly List<AgentLaunchDecision> _decisions = [];
    private int _exitCode;

    public IReadOnlyList<AgentLaunchRequest> Requests => _requests;
    public IReadOnlyList<AgentLaunchDecision> Decisions => _decisions;

    public FakeAgentLauncher Returns(int exitCode)
    {
        _exitCode = exitCode;
        return this;
    }

    public async Task<int> LaunchAsync(AgentLaunchRequest request, IAgentLaunchHost host, CancellationToken cancellationToken)
    {
        lock (_requests)
        {
            _requests.Add(request);
        }

        var launchId = Guid.NewGuid();
        var running = await host.ReportAsync(new AgentLaunchReport(agent, null, launchId, System.Environment.ProcessId, AgentLaunchPhase.Running), cancellationToken);
        var exited = await host.ReportAsync(new AgentLaunchReport(agent, null, launchId, System.Environment.ProcessId, AgentLaunchPhase.Exited), cancellationToken);
        lock (_requests)
        {
            _decisions.Add(running);
            _decisions.Add(exited);
        }

        return _exitCode;
    }
}
