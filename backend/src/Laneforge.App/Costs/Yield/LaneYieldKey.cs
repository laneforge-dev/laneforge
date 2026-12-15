namespace Laneforge.App.Costs.Yield;

internal readonly record struct LaneYieldKey(Guid LaneId, string? Head, string BaseHead, string? Fork, bool BranchRemoved);
