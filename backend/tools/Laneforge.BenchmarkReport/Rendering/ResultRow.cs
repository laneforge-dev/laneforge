using Laneforge.BenchmarkReport.Reports;
using Laneforge.BenchmarkReport.Targets;

namespace Laneforge.BenchmarkReport.Rendering;

internal sealed record ResultRow(ScenarioResult? Before, ScenarioResult After, int? NewInIssue, TargetRow Target)
{
    public string Case => After.Key.Case;

    public double TargetShare => After.MedianNanoseconds / Target.MedianNanoseconds;
}
