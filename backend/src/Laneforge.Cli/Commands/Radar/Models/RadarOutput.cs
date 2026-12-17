namespace Laneforge.Cli.Commands.Radar.Models;

internal sealed record RadarOutput(
    string BaseBranch,
    string BaseCommit,
    DateTimeOffset AnalyzedAt,
    IReadOnlyList<RadarLaneOutput> Lanes,
    IReadOnlyList<RadarOverlapOutput> Overlaps,
    string? Error);
