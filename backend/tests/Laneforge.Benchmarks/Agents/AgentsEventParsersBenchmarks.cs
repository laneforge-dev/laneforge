using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Claude.Parsing;
using Laneforge.Agents.Claude.Sessions;
using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.Sessions;
using Laneforge.Agents.Models.Events;

namespace Laneforge.Benchmarks.Agents;

[Scenario(
    "Agents event parsers",
    "ClaudeEventParser.Parse / CodexEnvelope.Read + CodexEventParser.Parse",
    85,
    "69/85-a-agents-module",
    "10,000 Claude stream-json lines (`agents/claude-10k.jsonl`) and 10,000 Codex JSON-RPC messages (`agents/codex-10k.jsonl`), one full pass per operation")]
public class AgentsEventParsersBenchmarks : BenchmarkBase
{
    private readonly List<AgentEvent> _events = new(16);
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
        var state = new ClaudeSessionState(null, "/repo");
        var count = 0;
        foreach (var line in _claude)
        {
            _events.Clear();
            ClaudeEventParser.Parse(line, state, _events);
            count += _events.Count;
        }

        return count;
    }

    [Benchmark]
    public int CodexParse()
    {
        var state = new CodexSessionState("/repo") { ThreadId = "t" };
        var count = 0;
        foreach (var message in _codex)
        {
            var envelope = CodexEnvelope.Read(message);
            if (envelope.Kind != CodexEnvelopeKind.Notification || envelope.Method == CodexMethod.Unknown)
            {
                continue;
            }

            _events.Clear();
            CodexEventParser.Parse(envelope.Method, message.AsSpan(envelope.Body), state, _events);
            count += _events.Count;
        }

        return count;
    }

    [Benchmark]
    [NewInIssue(85)]
    public int CodexEnvelopeOnly()
    {
        var count = 0;
        foreach (var message in _codex)
        {
            count += (int)CodexEnvelope.Read(message).Method;
        }

        return count;
    }
}
