namespace Laneforge.Core.Radar.Models;

internal sealed record RadarSnapshot(
    Guid RepositoryId,
    string BaseBranch,
    string BaseCommit,
    DateTimeOffset AnalyzedAt,
    IReadOnlyList<Lane> Lanes,
    IReadOnlyList<Overlap> Overlaps,
    string? Error);
