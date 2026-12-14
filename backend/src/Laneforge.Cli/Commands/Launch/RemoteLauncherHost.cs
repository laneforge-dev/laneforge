using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Models.Launcher;
using Laneforge.App.Abstraction.Live;

namespace Laneforge.Cli.Commands.Launch;

internal sealed class RemoteLauncherHost(ILiveApp live) : IAgentLaunchHost
{
    public async Task<AgentLaunchDecision> ReportAsync(AgentLaunchReport report, CancellationToken cancellationToken)
    {
        try
        {
            return await live.ReportLauncherAsync(report, cancellationToken);
        }
        catch (HostNotRunningException)
        {
            return AgentLaunchDecision.Run;
        }
    }
}
