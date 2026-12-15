namespace Laneforge.Contracts.Workspaces.Models;

public sealed record RadarSnapshotContract(
    Guid RepositoryId,
    string BaseBranch,
    string BaseCommit,
    DateTimeOffset AnalyzedAt,
    IReadOnlyList<LaneContract> Lanes,
    IReadOnlyList<OverlapContract> Overlaps,
    string? Error);
