using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Workspaces.Requests;

public sealed record CreateLaneRequest(string Name, string? BaseBranch = null, string? Branch = null);
