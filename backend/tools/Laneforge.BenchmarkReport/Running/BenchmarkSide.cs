namespace Laneforge.BenchmarkReport.Running;

internal sealed record BenchmarkSide(string Name, string ProjectPath, string ArtifactsPath)
{
    public const string Baseline = "baseline";
    public const string After = "after";
    public const string FixturesVariable = "LANEFORGE_BENCH_FIXTURES";
    public const string ArtifactsVariable = "LANEFORGE_BENCH_ARTIFACTS";
}
