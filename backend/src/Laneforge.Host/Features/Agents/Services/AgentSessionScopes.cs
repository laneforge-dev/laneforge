using System.Collections.Concurrent;
using Laneforge.Core.PendingInputs.Models;
using Laneforge.Host.Features.Agents.Models;
using Laneforge.Host.Features.PendingInputs.Services;

namespace Laneforge.Host.Features.Agents.Services;

[SingletonService]
internal sealed class AgentSessionScopes(IServiceScopeFactory scopeFactory, PendingInputStore pendingInputs)
{
    private readonly ConcurrentDictionary<Task, byte> _running = new();

    public Task Start(Func<Task> work)
    {
        var task = Task.Run(work, CancellationToken.None);
        _running.TryAdd(task, 0);
        _ = task.ContinueWith(
            completed => _running.TryRemove(completed, out _),
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
        return task;
    }

    public async Task WhenIdleAsync(CancellationToken cancellationToken)
    {
        while (_running.Keys.Where(task => !task.IsCompleted).ToArray() is { Length: > 0 } pending
               && !cancellationToken.IsCancellationRequested)
        {
            await Task.WhenAll(pending)
                .WaitAsync(cancellationToken)
                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    public async Task RunAsync(Func<AgentSessionManager, Task> action)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<AgentSessionManager>());
    }

    public async Task PumpAsync(Guid sessionId, Guid? repositoryId, LiveAgentRun live)
    {
        try
        {
            await foreach (var agentEvent in live.Run.Events.ReadAllAsync())
            {
                await RunAsync(manager => manager.HandleRunEventAsync(sessionId, repositoryId, live, agentEvent));
            }
        }
        finally
        {
            await RunAsync(manager => manager.EndRunAsync(sessionId, live));
        }
    }

    public async Task DeliverAnswerAsync(Guid sessionId, LiveAgentRun live, Guid pendingId, PendingInputRequest request)
    {
        var answer = await pendingInputs.WaitForAnswerAsync(pendingId, CancellationToken.None);
        live.PendingInputs.TryRemove(request.RequestId, out _);
        if (answer is not null)
        {
            await RunAsync(manager => manager.RespondAsync(sessionId, live, request, answer));
        }
    }
}
