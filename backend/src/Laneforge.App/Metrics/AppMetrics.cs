using System.Diagnostics.Metrics;

namespace Laneforge.App.Metrics;

internal static class AppMetrics
{
    public const string MeterName = "Laneforge.App";
    public static readonly Meter Meter = new(MeterName);
}
