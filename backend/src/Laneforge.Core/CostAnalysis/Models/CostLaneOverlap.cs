namespace Laneforge.Core.CostAnalysis.Models;

internal sealed record CostLaneOverlap(
    Guid RepositoryId,
    IReadOnlyList<string> LaneNames,
    IReadOnlyList<string> WorktreePaths,
    int Files);
