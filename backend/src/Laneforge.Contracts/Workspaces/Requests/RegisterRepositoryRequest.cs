using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Workspaces.Requests;

public sealed record RegisterRepositoryRequest(string Path, string? BaseBranch = null);
