using Laneforge.Contracts.Features.Repositories.Endpoints.GetRepositoryBranches;

namespace Laneforge.Host.Features.Repositories.Endpoints.GetRepositoryBranches;

internal sealed record GetRepositoryBranchesQuery(Guid RepositoryId) : IQuery<GetRepositoryBranchesResponse>;
