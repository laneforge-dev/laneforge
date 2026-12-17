using Laneforge.Contracts.Workspaces.Responses;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.Branches;

public sealed record GetRepositoryBranchesQuery(Guid RepositoryId) : IQuery<GetRepositoryBranchesResponse>;
