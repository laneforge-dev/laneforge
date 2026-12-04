using Laneforge.Host.Features.Settings.Services;

namespace Laneforge.Host.Features.Settings.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed class SettingsLoaderService(SettingsService settingsService) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => settingsService.LoadAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
