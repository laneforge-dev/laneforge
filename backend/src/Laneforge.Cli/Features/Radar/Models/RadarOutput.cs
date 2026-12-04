namespace Laneforge.Cli.Features.Radar.Models;

internal sealed record RadarOutput(
    string BaseBranch,
    string BaseCommit,
    DateTimeOffset AnalyzedAt,
    IReadOnlyList<RadarLaneOutput> Lanes,
    IReadOnlyList<RadarOverlapOutput> Overlaps,
    string? Error)
{
    public static RadarOutput From(RadarSnapshot snapshot) => new(
        snapshot.BaseBranch,
        snapshot.BaseCommit,
        snapshot.AnalyzedAt,
        [.. snapshot.Lanes.Select(lane => new RadarLaneOutput(
            lane.Name,
            lane.Kind.ToString().ToLowerInvariant(),
            lane.AheadBy,
            lane.BehindBy,
            lane.ChangedFiles.Count,
            lane.HasUncommittedChanges))],
        [.. snapshot.Overlaps.Select(overlap => new RadarOverlapOutput(
            overlap.Path,
            [.. overlap.Lanes.Select(lane => lane.LaneName)]))],
        snapshot.Error);
}
