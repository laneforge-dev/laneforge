using System.Text;
using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.Sessions;
using Laneforge.Agents.Models.Events;

namespace Laneforge.Benchmarks.Agents;

public class CodexEventParserBenchmarks : BenchmarkBase
{
    private readonly List<AgentEvent> _events = new(16);
    private byte[][] _messages = null!;

    [GlobalSetup]
    public void Setup() => _messages = AgentBenchmarkData.CodexMessages().Select(Encoding.UTF8.GetBytes).ToArray();

    [Benchmark]
    public int EnvelopeAndParse()
    {
        var state = new CodexSessionState("/repo") { ThreadId = "t" };
        var count = 0;
        foreach (var message in _messages)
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
    public int EnvelopeOnly()
    {
        var count = 0;
        foreach (var message in _messages)
        {
            count += (int)CodexEnvelope.Read(message).Method;
        }

        return count;
    }
}
