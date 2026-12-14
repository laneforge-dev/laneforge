using Laneforge.Agents.Abstraction.Observed;

namespace Laneforge.Agents.Common.Observed;

internal static class ObservedLines
{
    public static int Parse<TParser, TState>(ReadOnlySpan<byte> data, TParser parser, TState state, List<AgentEvent> events)
        where TParser : struct, IObservedLineParser<TState>
        where TState : IObservedState
    {
        var consumed = 0;
        while (true)
        {
            var newline = data[consumed..].IndexOf((byte)'\n');
            if (newline < 0)
            {
                return consumed;
            }

            var line = data.Slice(consumed, newline);
            if (!line.IsEmpty && line[^1] == (byte)'\r')
            {
                line = line[..^1];
            }

            if (!line.IsEmpty)
            {
                parser.Parse(line, state, events);
            }

            consumed += newline + 1;
        }
    }
}
