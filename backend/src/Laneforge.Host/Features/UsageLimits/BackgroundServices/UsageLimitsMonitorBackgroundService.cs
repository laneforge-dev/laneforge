using Laneforge.Host.Features.UsageLimits.Options;
using Laneforge.Host.Features.UsageLimits.Services;

namespace Laneforge.Host.Features.UsageLimits.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed partial class UsageLimitsMonitorBackgroundService(
    IServiceScopeFactory scopeFactory,
    UsageLimitUpdates updates,
    IOptions<UsageLimitsOptions> options,
    TimeProvider timeProvider,
    ILogger<UsageLimitsMonitorBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.WhenAll(PollAsync(stoppingToken), ApplyUpdatesAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task PollAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            return;
        }

        await Task.Yield();
        await RefreshDueAsync(stoppingToken);

        using var timer = new PeriodicTimer(options.Value.CheckInterval, timeProvider);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RefreshDueAsync(stoppingToken);
        }
    }

    private async Task ApplyUpdatesAsync(CancellationToken stoppingToken)
    {
        await foreach (var update in updates.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<UsageLimitsService>()
                    .ApplyUpdateAsync(update.Provider, update.Update, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogUpdateFailed(exception);
            }
        }
    }

    private async Task RefreshDueAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<UsageLimitsService>().RefreshDueAsync(stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogRefreshFailed(exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Usage limit refresh failed")]
    private partial void LogRefreshFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Applying a usage limit update failed")]
    private partial void LogUpdateFailed(Exception exception);
}
