using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Workspaces.Responses;

public sealed record GetRepositoryBranchesResponse(
    Guid RepositoryId,
    string BaseBranch,
    IReadOnlyList<RepositoryBranchContract> Branches);
