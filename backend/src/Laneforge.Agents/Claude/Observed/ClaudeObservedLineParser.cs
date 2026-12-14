using Laneforge.Agents.Abstraction.Observed;
using Laneforge.Agents.Claude.Parsing;

namespace Laneforge.Agents.Claude.Observed;

internal readonly struct ClaudeObservedLineParser : IObservedLineParser<ClaudeObservedState>
{
    public void Parse(ReadOnlySpan<byte> line, ClaudeObservedState state, List<AgentEvent> events)
    {
        if (!JsonLine.TryRead(line, ClaudeJsonContext.Default.ClaudeTranscriptEntry, out var entry))
        {
            AgentsMetrics.ParseFailed(ClaudeAgent.Id);
            return;
        }

        ClaudeObservedParser.Apply(state, entry, events);
    }
}
