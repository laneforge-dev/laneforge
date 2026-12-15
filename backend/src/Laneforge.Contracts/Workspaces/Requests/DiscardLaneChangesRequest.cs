using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Workspaces.Requests;

public sealed record DiscardLaneChangesRequest(IReadOnlyList<string>? Paths);
