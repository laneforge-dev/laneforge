using Laneforge.Agents.Abstraction.Observed;
using Laneforge.Agents.Claude.Observed;

namespace Laneforge.Agents.Claude.Transcripts;

internal readonly struct ClaudeCostStateLineParser : IObservedLineParser<ClaudeObservedState>
{
    private static ReadOnlySpan<byte> CostState => "\"cost-state\""u8;

    public void Parse(ReadOnlySpan<byte> line, ClaudeObservedState state, List<AgentEvent> events)
    {
        if (line.IndexOf(CostState) >= 0)
        {
            new ClaudeObservedLineParser().Parse(line, state, events);
        }
    }
}
