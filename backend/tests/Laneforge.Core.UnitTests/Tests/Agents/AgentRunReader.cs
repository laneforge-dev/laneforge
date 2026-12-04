using Laneforge.Core.Abstraction.Agents;

namespace Laneforge.Core.UnitTests.Tests.Agents;

internal static class AgentRunReader
{
    public static async Task<List<AgentEvent>> ReadUntilAsync(
        IAgentRun run,
        Func<AgentEvent, bool> predicate,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);
        List<AgentEvent> events = [];
        await foreach (var agentEvent in run.Events.ReadAllAsync(timeoutSource.Token))
        {
            events.Add(agentEvent);
            if (predicate(agentEvent))
            {
                break;
            }
        }

        return events;
    }
}
