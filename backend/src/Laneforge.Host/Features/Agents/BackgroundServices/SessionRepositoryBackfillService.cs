using Laneforge.Host.Features.Agents.Services;

namespace Laneforge.Host.Features.Agents.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed partial class SessionRepositoryBackfillService(
    IServiceScopeFactory scopeFactory,
    ILogger<SessionRepositoryBackfillService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<SessionRepositoryBackfill>().RunOnceAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            LogBackfillFailed(exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Attaching existing sessions to their repositories failed")]
    private partial void LogBackfillFailed(Exception exception);
}
