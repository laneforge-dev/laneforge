namespace Laneforge.App.Costs.Insights;

internal sealed record CostLaneOverlap(Guid RepositoryId, IReadOnlyList<string> LaneNames, IReadOnlyList<string> WorktreePaths, int Files);
