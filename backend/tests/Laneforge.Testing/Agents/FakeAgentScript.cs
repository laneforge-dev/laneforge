using Laneforge.Agents.Models.Events;

namespace Laneforge.Testing.Agents;

public sealed class FakeAgentScript
{
    private readonly Queue<IReadOnlyList<AgentEvent>> _turns = new();

    public static FakeAgentScript Empty => new();

    public FakeAgentScript Then(params AgentEvent[] events)
    {
        lock (_turns)
        {
            _turns.Enqueue(events);
        }

        return this;
    }

    public IReadOnlyList<AgentEvent> NextTurn()
    {
        lock (_turns)
        {
            return _turns.TryDequeue(out var events) ? events : [];
        }
    }
}
