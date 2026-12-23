using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Workspaces.Requests;

public sealed record CommitLaneChangesRequest(string? Message, IReadOnlyList<string>? Paths);
