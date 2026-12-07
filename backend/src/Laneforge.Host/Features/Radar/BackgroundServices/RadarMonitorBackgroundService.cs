using Laneforge.Host.Features.Radar.Options;
using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.Repositories.Extensions;

namespace Laneforge.Host.Features.Radar.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed partial class RadarMonitorBackgroundService(
    IServiceScopeFactory scopeFactory,
    RadarRefreshRequests refreshRequests,
    IOptions<RadarOptions> options,
    ILogger<RadarMonitorBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.WhenAll(PollAsync(stoppingToken), ProcessRefreshRequestsAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task PollAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        await RefreshAllAsync(stoppingToken);

        using var timer = new PeriodicTimer(options.Value.PollInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RefreshAllAsync(stoppingToken);
        }
    }

    private async Task ProcessRefreshRequestsAsync(CancellationToken stoppingToken)
    {
        await foreach (var repositoryId in refreshRequests.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var database = scope.ServiceProvider.GetRequiredService<ILaneforgeDatabase>();
                var radarService = scope.ServiceProvider.GetRequiredService<ConflictRadarService>();
                if (await database.Repositories.FindAsync(repositoryId, stoppingToken) is { } repository)
                {
                    await radarService.RefreshAsync(repository.ToRadarRepository(), stoppingToken);
                }
                else
                {
                    radarService.Forget(repositoryId);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogRefreshFailed(repositoryId.ToString(), exception);
            }
        }
    }

    private async Task RefreshAllAsync(CancellationToken stoppingToken)
    {
        IReadOnlyList<StoredRepository> repositories;
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            repositories = await scope.ServiceProvider.GetRequiredService<ILaneforgeDatabase>()
                .Repositories.OrderByName().ToListAsync(stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogRefreshFailed("all repositories", exception);
            return;
        }

        foreach (var repository in repositories)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<ConflictRadarService>()
                    .RefreshAsync(repository.ToRadarRepository(), stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogRefreshFailed(repository.Path, exception);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Radar refresh of {Repository} failed")]
    private partial void LogRefreshFailed(string repository, Exception exception);
}
