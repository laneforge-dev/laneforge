using Laneforge.Git.Models.Overlaps;

namespace Laneforge.App.Workspaces.Radar;

internal sealed record RadarSnapshot(
    Guid RepositoryId,
    string BaseBranch,
    string BaseCommit,
    IReadOnlyList<RadarLane> Lanes,
    IReadOnlyList<RadarOverlap> Overlaps,
    DisplayText? Error);
