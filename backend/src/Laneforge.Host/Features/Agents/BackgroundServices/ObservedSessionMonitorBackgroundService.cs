using Laneforge.Core.Agents.Observed.Options;
using Laneforge.Host.Features.Agents.Services;

namespace Laneforge.Host.Features.Agents.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed partial class ObservedSessionMonitorBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<ObservedSessionsOptions> options,
    ILogger<ObservedSessionMonitorBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            return;
        }

        await Task.Yield();
        try
        {
            await ScanAsync(stoppingToken);
            using var timer = new PeriodicTimer(options.Value.ScanInterval);
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await ScanAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task ScanAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ObservedSessionIngestor>().ScanAsync(stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogScanFailed(exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Scanning observed agent sessions failed")]
    private partial void LogScanFailed(Exception exception);
}
