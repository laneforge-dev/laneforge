using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Launcher;
using Laneforge.App.Abstraction.Live;
using Laneforge.App.Live.Handoff;
using Laneforge.App.Live.Hooks;
using Mediator;

namespace Laneforge.App.Live;

[SingletonService(typeof(ILiveApp))]
internal sealed class InProcessLiveApp(IServiceScopeFactory scopes) : ILiveApp
{
    public async Task<HookReply> HookAsync(AgentId agentId, AgentHookKind hookKind, ReadOnlyMemory<byte> body, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        return await mediator.Send(new HandleHookCommand(agentId, hookKind, body), cancellationToken);
    }

    public async Task<AgentLaunchDecision> ReportLauncherAsync(AgentLaunchReport report, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new ReportLauncherCommand(report), cancellationToken);
    }

    public async Task<TResult> SendAsync<TResult>(ILiveCommand<TResult> command, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(command, cancellationToken);
    }
}
