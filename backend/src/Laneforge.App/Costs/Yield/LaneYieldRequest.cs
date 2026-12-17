using Laneforge.Git.Abstraction.Repositories;

namespace Laneforge.App.Costs.Yield;

internal sealed record LaneYieldRequest(IGitRepository Repository, CostLane Lane, string BaseHead, string Head, string Fork);
