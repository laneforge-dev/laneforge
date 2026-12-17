using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Launcher;

namespace Laneforge.App.Abstraction.Live;

public interface ILiveApp
{
    Task<HookReply> HookAsync(AgentId agentId, AgentHookKind hookKind, ReadOnlyMemory<byte> body, CancellationToken cancellationToken);

    Task<AgentLaunchDecision> ReportLauncherAsync(AgentLaunchReport report, CancellationToken cancellationToken);

    Task<TResult> SendAsync<TResult>(ILiveCommand<TResult> command, CancellationToken cancellationToken);
}
