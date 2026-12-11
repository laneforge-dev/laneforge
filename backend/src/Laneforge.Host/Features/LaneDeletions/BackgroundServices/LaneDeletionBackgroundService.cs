using Laneforge.Host.Features.LaneDeletions.Options;
using Laneforge.Host.Features.LaneDeletions.Services;

namespace Laneforge.Host.Features.LaneDeletions.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed partial class LaneDeletionBackgroundService(
    IServiceScopeFactory scopeFactory,
    LaneDeletionSignals signals,
    IOptions<LaneDeletionOptions> options,
    ILogger<LaneDeletionBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await ProcessAsync(stoppingToken);
                using var wait = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                wait.CancelAfter(options.Value.CheckInterval);
                try
                {
                    await signals.Requests.WaitToReadAsync(wait.Token);
                }
                catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
                {
                }

                while (signals.Requests.TryRead(out _))
                {
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task ProcessAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<LaneDeletionService>().ProcessPendingAsync(stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogProcessFailed(exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Processing pending lane deletions failed")]
    private partial void LogProcessFailed(Exception exception);
}
