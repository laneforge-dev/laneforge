namespace Laneforge.Core.CostAnalysis.Models;

internal sealed record CostLaneReference(
    string Key,
    string Label,
    Guid? RepositoryId,
    string? Branch,
    StoredLane? StoredLane);
