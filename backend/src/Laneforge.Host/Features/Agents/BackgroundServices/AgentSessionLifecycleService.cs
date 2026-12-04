using Laneforge.Host.Features.Agents.Services;

namespace Laneforge.Host.Features.Agents.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed class AgentSessionLifecycleService(AgentSessionManager manager) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) =>
        manager.MarkInterruptedSessionsStoppedAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => manager.StopAllAsync(cancellationToken);
}
