using System.Diagnostics.Metrics;

namespace Laneforge.Agents.Metrics;

internal static class AgentsMetrics
{
    public const string MeterName = "Laneforge.Agents";

    public static readonly Meter Meter = new(MeterName);

    public static readonly Counter<long> ProcessStarts = Meter.CreateCounter<long>("laneforge.agents.process.starts");

    public static readonly Counter<long> EventsParsed = Meter.CreateCounter<long>("laneforge.agents.events.parsed");

    public static readonly Counter<long> ParseFailures = Meter.CreateCounter<long>("laneforge.agents.parse.failures");

    public static readonly Counter<long> ObservedBytes = Meter.CreateCounter<long>("laneforge.agents.observed.bytes_read", "By");

    public static readonly Histogram<double> CodexRpcDuration = Meter.CreateHistogram<double>("laneforge.agents.codex.rpc.duration", "ms");

    public static void ProcessStarted() => ProcessStarts.Add(1);

    public static void Parsed(AgentId agent, int events)
    {
        if (events > 0 && EventsParsed.Enabled)
        {
            EventsParsed.Add(events, new KeyValuePair<string, object?>("agent", agent.Value));
        }
    }

    public static void ParseFailed(AgentId agent)
    {
        if (ParseFailures.Enabled)
        {
            ParseFailures.Add(1, new KeyValuePair<string, object?>("agent", agent.Value));
        }
    }

    public static void ObservedBytesRead(long bytes)
    {
        if (bytes > 0)
        {
            ObservedBytes.Add(bytes);
        }
    }

    public static void RpcCompleted(string method, string transport, TimeSpan elapsed)
    {
        if (CodexRpcDuration.Enabled)
        {
            CodexRpcDuration.Record(
                elapsed.TotalMilliseconds,
                new KeyValuePair<string, object?>("method", method),
                new KeyValuePair<string, object?>("transport", transport));
        }
    }
}
