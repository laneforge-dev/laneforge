using Laneforge.Contracts.Features.Repositories.Models;

namespace Laneforge.Contracts.Features.Repositories.Endpoints.GetRepositoryBranches;

public sealed record GetRepositoryBranchesResponse(
    Guid RepositoryId,
    string BaseBranch,
    IReadOnlyList<RepositoryBranchContract> Branches);
