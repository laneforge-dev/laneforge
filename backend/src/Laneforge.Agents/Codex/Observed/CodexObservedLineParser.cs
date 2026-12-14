using Laneforge.Agents.Abstraction.Observed;
using Laneforge.Agents.Codex.Parsing;

namespace Laneforge.Agents.Codex.Observed;

internal readonly struct CodexObservedLineParser : IObservedLineParser<CodexObservedState>
{
    public void Parse(ReadOnlySpan<byte> line, CodexObservedState state, List<AgentEvent> events)
    {
        if (!JsonLine.TryRead(line, CodexJsonContext.Default.CodexRolloutLine, out var entry))
        {
            AgentsMetrics.ParseFailed(CodexAgent.Id);
            return;
        }

        CodexObservedParser.Apply(state, entry, events);
    }
}
