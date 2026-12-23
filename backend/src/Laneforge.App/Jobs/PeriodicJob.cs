using Laneforge.App.Abstraction.Jobs;
using Laneforge.App.Startup;
using Microsoft.Extensions.Hosting;

namespace Laneforge.App.Jobs;

internal abstract partial class PeriodicJob<TService>(
    IServiceScopeFactory scopes,
    JobTrigger<TService> trigger,
    AppStartupGate gate,
    TimeProvider time,
    ILogger logger) : BackgroundService
    where TService : class, IJobService
{
    protected abstract TimeSpan Interval { get; }

    protected virtual bool RunOnStart => true;

    protected sealed override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await gate.WaitAsync(stoppingToken);
            if (!RunOnStart)
            {
                await WaitForNextRunAsync(stoppingToken);
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                await RunOnceAsync(stoppingToken);
                await WaitForNextRunAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            using var run = await scope.ServiceProvider.GetRequiredService<JobGate>().EnterAsync(cancellationToken);
            await scope.ServiceProvider.GetRequiredService<TService>().RunAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogRunFailed(typeof(TService).Name, exception);
        }
    }

    private async Task WaitForNextRunAsync(CancellationToken cancellationToken)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var delay = Task.Delay(Interval, time, linked.Token);
        var requested = trigger.WaitAsync(linked.Token).AsTask();
        await Task.WhenAny(delay, requested);
        await linked.CancelAsync();
        cancellationToken.ThrowIfCancellationRequested();
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Job {Job} failed")]
    private partial void LogRunFailed(string job, Exception exception);
}
