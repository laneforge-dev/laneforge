namespace Laneforge.Contracts.Features.LaneGit.Endpoints.CommitLaneChanges;

public sealed record CommitLaneChangesRequest(string? Message, IReadOnlyList<string>? Paths);
