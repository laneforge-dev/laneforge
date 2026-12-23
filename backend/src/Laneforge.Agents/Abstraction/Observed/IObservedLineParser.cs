namespace Laneforge.Agents.Abstraction.Observed;

internal interface IObservedLineParser<in TState> where TState : IObservedState
{
    void Parse(ReadOnlySpan<byte> line, TState state, List<AgentEvent> events);
}
