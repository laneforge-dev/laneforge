using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Launcher;
using Laneforge.Contracts.Live.Models;

namespace Laneforge.Server.Endpoints.Live;

internal static class LauncherMapping
{
    public static AgentLaunchReport ToAgent(string agentId, LauncherReport report) =>
        new(new AgentId(agentId), report.ExternalSessionId, report.LaunchId, report.Pid, report.Phase switch
        {
            LauncherPhase.Running => AgentLaunchPhase.Running,
            LauncherPhase.Exited => AgentLaunchPhase.Exited,
            _ => AgentLaunchPhase.Return
        });

    public static LauncherDecision ToContract(AgentLaunchDecision decision) => decision switch
    {
        AgentLaunchDecision.Run => LauncherDecision.Run,
        AgentLaunchDecision.Stop => LauncherDecision.Stop,
        AgentLaunchDecision.Moved => LauncherDecision.Moved,
        AgentLaunchDecision.Returned => LauncherDecision.Returned,
        AgentLaunchDecision.Busy => LauncherDecision.Busy,
        _ => LauncherDecision.Blocked
    };
}
