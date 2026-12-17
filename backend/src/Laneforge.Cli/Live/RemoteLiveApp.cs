using System.Net;
using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Launcher;
using Laneforge.App.Abstraction.Live;
using Laneforge.Common.Abstraction.Memory;
using Laneforge.Contracts.Common;

namespace Laneforge.Cli.Live;

internal sealed class RemoteLiveApp(LiveHostConnection connection, IAgentFactory agents, IBufferPool pool) : ILiveApp
{
    private static readonly TimeSpan LauncherTimeout = TimeSpan.FromSeconds(6);

    public async Task<HookReply> HookAsync(AgentId agentId, AgentHookKind hookKind, ReadOnlyMemory<byte> body, CancellationToken cancellationToken)
    {
        var timeout = agents.Get(agentId).Hooks.Describe(hookKind).Timeout;
        var response = await connection.PostAsync(ApiRoutes.Hooks.For(agentId.Value, hookKind.ToText()), body, timeout, cancellationToken);
        if (response.Status == HttpStatusCode.Accepted)
        {
            return new HookReply(HookReplyStatus.Retry, null);
        }

        if (response.Body is { Length: > 0 } reply)
        {
            return new HookReply(HookReplyStatus.Answered, reply);
        }

        response.Body?.Dispose();
        return new HookReply(HookReplyStatus.Default, null);
    }

    public async Task<AgentLaunchDecision> ReportLauncherAsync(AgentLaunchReport report, CancellationToken cancellationToken)
    {
        using var request = pool.Rent<byte>(256);
        LauncherJson.WriteReport(report, request);
        var response = await connection.PostAsync(ApiRoutes.Live.Launcher(report.Agent.Value), request.Written, LauncherTimeout, cancellationToken);
        using var body = response.Body;
        return body is not null && LauncherJson.TryReadDecision(body.WrittenSpan, out var decision) ? decision : AgentLaunchDecision.Run;
    }

    public Task<TResult> SendAsync<TResult>(ILiveCommand<TResult> command, CancellationToken cancellationToken) =>
        LiveCommandRoutes.SendAsync(command);
}
