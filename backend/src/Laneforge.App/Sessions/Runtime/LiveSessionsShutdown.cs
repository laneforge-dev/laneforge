using Microsoft.Extensions.Hosting;

namespace Laneforge.App.Sessions.Runtime;

internal sealed class LiveSessionsShutdown(LiveSessions liveSessions) : IHostedLifecycleService
{
    public Task StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => StopSessionsAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => StopSessionsAsync(cancellationToken);

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task StopSessionsAsync(CancellationToken cancellationToken)
    {
        var running = liveSessions.All();
        await liveSessions.StopAllAsync(cancellationToken);
        foreach (var live in running)
        {
            await live.Loop.WaitAsync(cancellationToken);
        }
    }
}
