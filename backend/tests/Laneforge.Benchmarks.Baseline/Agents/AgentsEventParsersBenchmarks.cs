using System.Text;
using BenchmarkDotNet.Attributes;
using Laneforge.Core.Agents.ClaudeCode;
using Laneforge.Core.Agents.Codex;
using Laneforge.Core.Agents.Json;

namespace Laneforge.Benchmarks.Baseline.Agents;

[Scenario("ClaudeCodeEventParser.Parse(string) / JsonLine.TryRead<JsonRpcMessage> + CodexEventParser.Parse")]
public class AgentsEventParsersBenchmarks : BenchmarkBase
{
    private byte[][] _claude = [];
    private byte[][] _codex = [];

    [GlobalSetup]
    public void Setup()
    {
        _claude = BenchmarkFixtures.Lines("agents/claude-10k.jsonl");
        _codex = BenchmarkFixtures.Lines("agents/codex-10k.jsonl");
    }

    [Benchmark]
    public int ClaudeParse()
    {
        var parser = new ClaudeCodeEventParser();
        var count = 0;
        foreach (var line in _claude)
        {
            count += parser.Parse(Encoding.UTF8.GetString(line)).Count;
        }

        return count;
    }

    [Benchmark]
    public int CodexParse()
    {
        var parser = new CodexEventParser { ThreadId = "t" };
        var count = 0;
        foreach (var line in _codex)
        {
            if (JsonLine.TryRead(Encoding.UTF8.GetString(line), CodexJsonContext.Default.JsonRpcMessage) is { Method: { } method, HasId: false } message)
            {
                count += parser.Parse(method, message.Params).Count;
            }
        }

        return count;
    }
}
