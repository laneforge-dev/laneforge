using Laneforge.Host.Features.Agents.Services;

namespace Laneforge.Host.Features.Agents.BackgroundServices;

[SingletonService(typeof(IHostedService))]
internal sealed class AgentSessionLifecycleService(AgentSessionScopes scopes, AgentRunRegistry registry) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) =>
        scopes.RunAsync(manager => manager.MarkInterruptedSessionsStoppedAsync(cancellationToken));

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await scopes.RunAsync(manager => manager.StopAllAsync(cancellationToken));
        await scopes.WhenIdleAsync(cancellationToken);
        if (cancellationToken.IsCancellationRequested)
        {
            await TerminateRemainingRunsAsync();
        }
    }

    private async Task TerminateRemainingRunsAsync()
    {
        var remaining = registry.Runs.Values.ToArray();
        foreach (var live in remaining)
        {
            live.ShuttingDown = true;
            live.Run.Terminate();
        }

        await Task.WhenAll(remaining.Select(live => live.Pump))
            .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }
}
