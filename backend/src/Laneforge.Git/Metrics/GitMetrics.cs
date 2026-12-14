using System.Diagnostics.Metrics;

namespace Laneforge.Git.Metrics;

internal static class GitMetrics
{
    public const string MeterName = "Laneforge.Git";
    public static readonly Meter Meter = new(MeterName);
}
