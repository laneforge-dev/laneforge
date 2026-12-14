namespace Laneforge.Benchmarks.Git.Baseline;

internal sealed record Overlap(string Path, IReadOnlyList<OverlapLane> Lanes)
{
    public OverlapRisk Risk { get; init; }

    public string Summary { get; init; } = "";
}
