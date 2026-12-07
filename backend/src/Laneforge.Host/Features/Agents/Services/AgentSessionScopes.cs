using Laneforge.Core.PendingInputs.Models;
using Laneforge.Host.Features.Agents.Models;
using Laneforge.Host.Features.PendingInputs.Services;

namespace Laneforge.Host.Features.Agents.Services;

[SingletonService]
internal sealed class AgentSessionScopes(IServiceScopeFactory scopeFactory, PendingInputService pendingInputs)
{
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
        var answer = await pendingInputs.WaitForAnswerAsync(pendingId, null, CancellationToken.None);
        live.PendingInputs.TryRemove(request.RequestId, out _);
        if (answer is not null)
        {
            await RunAsync(manager => manager.RespondAsync(sessionId, live, request, answer));
        }
    }
}
