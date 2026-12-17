using Microsoft.Extensions.Hosting;

namespace Laneforge.App.Sessions.Runtime;

internal sealed class LiveSessionsShutdown(LiveSessions liveSessions) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        var running = liveSessions.All();
        await liveSessions.StopAllAsync(cancellationToken);
        foreach (var live in running)
        {
            await live.Loop.WaitAsync(cancellationToken);
        }
    }
}
