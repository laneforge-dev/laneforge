using Laneforge.Agents.Abstraction.Observed;
using Laneforge.Agents.Claude.Parsing;
using Laneforge.Agents.Claude.Protocol.Transcript;

namespace Laneforge.Agents.Claude.Observed;

internal readonly struct ClaudeObservedLineParser : IObservedLineParser<ClaudeObservedState>
{
    private static readonly PolymorphicJsonLine<ClaudeTranscriptEntry> Entries = new(ClaudeJsonContext.Default.ClaudeTranscriptEntry);

    public void Parse(ReadOnlySpan<byte> line, ClaudeObservedState state, List<AgentEvent> events)
    {
        if (!Entries.TryRead(line, out var entry))
        {
            AgentsMetrics.ParseFailed(ClaudeAgent.Id);
            return;
        }

        ClaudeObservedParser.Apply(state, entry, events);
    }
}
