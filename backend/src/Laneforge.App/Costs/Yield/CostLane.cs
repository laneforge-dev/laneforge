using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Costs.Yield;

internal sealed record CostLane(Guid LaneId, Guid RepositoryId, string RepositoryPath, string BaseBranch, LaneKind Kind, string? Branch, string? ForkCommit, string? LastHeadCommit, DateTimeOffset? MergedAt, bool Deleted);
