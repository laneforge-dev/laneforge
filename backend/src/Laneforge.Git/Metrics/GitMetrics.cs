using System.Diagnostics.Metrics;

namespace Laneforge.Git.Metrics;

internal static class GitMetrics
{
    public const string MeterName = "Laneforge.Git";

    public static readonly Meter Meter = new(MeterName);

    public static readonly Histogram<double> CommandDuration = Meter.CreateHistogram<double>("laneforge.git.command.duration", "ms");

    public static readonly Counter<long> LockRetries = Meter.CreateCounter<long>("laneforge.git.command.lock_retries");

    public static readonly Counter<long> UndoSteps = Meter.CreateCounter<long>("laneforge.git.undo.steps");

    public static readonly Counter<long> FinalizeSteps = Meter.CreateCounter<long>("laneforge.git.finalize.steps");
}
