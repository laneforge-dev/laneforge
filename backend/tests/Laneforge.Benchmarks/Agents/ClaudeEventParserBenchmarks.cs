using System.Text;
using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Claude.Parsing;
using Laneforge.Agents.Claude.Sessions;
using Laneforge.Agents.Models.Events;

namespace Laneforge.Benchmarks.Agents;

public class ClaudeEventParserBenchmarks : BenchmarkBase
{
    private readonly List<AgentEvent> _events = new(16);
    private byte[][] _lines = null!;

    [GlobalSetup]
    public void Setup() => _lines = AgentBenchmarkData.ClaudeStream().Select(Encoding.UTF8.GetBytes).ToArray();

    [Benchmark]
    public int Parse()
    {
        var state = new ClaudeSessionState(null, "/repo");
        var count = 0;
        foreach (var line in _lines)
        {
            _events.Clear();
            ClaudeEventParser.Parse(line, state, _events);
            count += _events.Count;
        }

        return count;
    }
}
