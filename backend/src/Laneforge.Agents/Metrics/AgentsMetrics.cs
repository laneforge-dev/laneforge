using System.Diagnostics.Metrics;

namespace Laneforge.Agents.Metrics;

internal static class AgentsMetrics
{
    public const string MeterName = "Laneforge.Agents";
    public static readonly Meter Meter = new(MeterName);
}
