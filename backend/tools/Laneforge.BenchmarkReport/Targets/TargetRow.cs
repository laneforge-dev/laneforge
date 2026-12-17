namespace Laneforge.BenchmarkReport.Targets;

internal sealed record TargetRow(string Scenario, string Case, double MedianNanoseconds, string Reason)
{
    public string Value => Duration.Format(MedianNanoseconds);
}
