using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Launcher;
using Laneforge.App.Abstraction.Live;
using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.Cli.Commands.Live;

[SingletonService(typeof(ILiveApp))]
internal sealed class RemoteLiveApp(HostClient host, IBufferPool pool) : ILiveApp
{
    private const int AcceptedStatusCode = 202;
    private static readonly TimeSpan LauncherTimeout = TimeSpan.FromSeconds(6);

    public TimeSpan HookTimeout { get; set; } = TimeSpan.FromSeconds(30);

    public async Task<HookReply> HookAsync(AgentId agentId, AgentHookKind hookKind, ReadOnlyMemory<byte> body, CancellationToken cancellationToken)
    {
        var response = await host.PostHookAsync(AgentRoutes.Hook(agentId, hookKind), body.ToArray(), HookTimeout, cancellationToken);
        return response.Status switch
        {
            HookResponseStatus.Unreachable => throw new HostNotRunningException(),
            HookResponseStatus.Delivered when response.StatusCode == AcceptedStatusCode => new HookReply(HookReplyStatus.Retry, null),
            HookResponseStatus.Delivered when response.Body.Length > 0 => new HookReply(HookReplyStatus.Answered, pool.Copy<byte>(response.Body)),
            _ => new HookReply(HookReplyStatus.Default, null)
        };
    }

    public async Task<AgentLaunchDecision> ReportLauncherAsync(AgentLaunchReport report, CancellationToken cancellationToken)
    {
        using var body = pool.Rent<byte>(256);
        LauncherJson.WriteReport(report, body);
        var response = await host.PostHookAsync(AgentRoutes.Launcher(report.Agent), body.Written.ToArray(), LauncherTimeout, cancellationToken);
        return response.Status == HookResponseStatus.Delivered && LauncherJson.TryReadDecision(response.Body, out var decision)
            ? decision
            : AgentLaunchDecision.Run;
    }

    public Task<TResult> SendAsync<TResult>(ILiveCommand<TResult> command, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Live commands run inside the Laneforge app.");
}
