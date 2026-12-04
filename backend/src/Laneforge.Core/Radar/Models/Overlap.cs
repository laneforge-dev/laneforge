namespace Laneforge.Core.Radar.Models;

internal sealed record Overlap(string Path, IReadOnlyList<OverlapLane> Lanes)
{
    public OverlapRisk Risk { get; init; } = OverlapRisk.High;

    public string Summary { get; init; } = "";
}
