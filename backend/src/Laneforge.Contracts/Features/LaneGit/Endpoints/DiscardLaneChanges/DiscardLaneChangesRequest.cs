namespace Laneforge.Contracts.Features.LaneGit.Endpoints.DiscardLaneChanges;

public sealed record DiscardLaneChangesRequest(IReadOnlyList<string>? Paths);
