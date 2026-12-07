using Laneforge.Host.Features.Settings.Services;

namespace Laneforge.Host.Features.Settings.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed class SettingsLoaderService(IServiceScopeFactory scopeFactory) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SettingsService>().LoadAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
