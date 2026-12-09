using Laneforge.Core.Attachments;
using Laneforge.Core.Blobs;

namespace Laneforge.Host.Features.Attachments.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed partial class BlobSweepBackgroundService(
    AttachmentStore attachments,
    BlobSweeper sweeper,
    TimeProvider timeProvider,
    ILogger<BlobSweepBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        try
        {
            await SweepAsync(stoppingToken);
            using var timer = new PeriodicTimer(Interval, timeProvider);
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await SweepAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task SweepAsync(CancellationToken stoppingToken)
    {
        try
        {
            await attachments.SweepAsync(stoppingToken);
            await sweeper.SweepAsync(stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogSweepFailed(exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Sweeping attachments and blobs failed")]
    private partial void LogSweepFailed(Exception exception);
}
