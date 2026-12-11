using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.Features.LiveSessions.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed class LiveMessageRestoreService(IServiceScopeFactory scopeFactory) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<LiveMessageStore>().RestoreQueuedAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
