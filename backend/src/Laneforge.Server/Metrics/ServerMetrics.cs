using System.Diagnostics.Metrics;

namespace Laneforge.Server.Metrics;

internal static class ServerMetrics
{
    public const string MeterName = "Laneforge.Server";
    public static readonly Meter Meter = new(MeterName);
}
