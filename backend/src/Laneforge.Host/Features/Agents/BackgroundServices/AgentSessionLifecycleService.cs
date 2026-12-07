using Laneforge.Host.Features.Agents.Services;

namespace Laneforge.Host.Features.Agents.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed class AgentSessionLifecycleService(AgentSessionScopes scopes) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) =>
        scopes.RunAsync(manager => manager.MarkInterruptedSessionsStoppedAsync(cancellationToken));

    public Task StopAsync(CancellationToken cancellationToken) =>
        scopes.RunAsync(manager => manager.StopAllAsync(cancellationToken));
}
