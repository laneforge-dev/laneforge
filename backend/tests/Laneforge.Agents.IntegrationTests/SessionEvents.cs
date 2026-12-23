using System.Threading.Channels;
using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Models.Events;

namespace Laneforge.Agents.IntegrationTests;

internal sealed class SessionEvents
{
    private readonly Channel<AgentEvent> _events = Channel.CreateUnbounded<AgentEvent>();

    public SessionEvents(IAgentSession session, CancellationToken cancellationToken) =>
        Pump = Task.Run(async () =>
        {
            await foreach (var agentEvent in session.Events(cancellationToken))
            {
                await _events.Writer.WriteAsync(agentEvent, cancellationToken);
            }

            _events.Writer.Complete();
        }, cancellationToken);

    public Task Pump { get; }

    public async Task<List<AgentEvent>> UntilAsync(Func<AgentEvent, bool> stop, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        var seen = new List<AgentEvent>();
        await foreach (var agentEvent in _events.Reader.ReadAllAsync(timeout.Token))
        {
            seen.Add(agentEvent);
            if (stop(agentEvent))
            {
                return seen;
            }
        }

        return seen;
    }
}
