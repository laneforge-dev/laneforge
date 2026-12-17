using Laneforge.Agents.Abstraction.Observed;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.Protocol.Rollout;

namespace Laneforge.Agents.Codex.Observed;

internal readonly struct CodexObservedLineParser : IObservedLineParser<CodexObservedState>
{
    private static readonly PolymorphicJsonLine<CodexRolloutLine> Entries = new(CodexJsonContext.Default.CodexRolloutLine);

    public void Parse(ReadOnlySpan<byte> line, CodexObservedState state, List<AgentEvent> events)
    {
        if (!Entries.TryRead(line, out var entry))
        {
            AgentsMetrics.ParseFailed(CodexAgent.Id);
            return;
        }

        CodexObservedParser.Apply(state, entry, events);
    }
}
