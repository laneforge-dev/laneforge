using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Contracts.Workspaces.Responses;
using Laneforge.Git.Abstraction;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.Branches;

internal sealed class GetRepositoryBranchesHandler(ILaneforgeStore store, IGit git) : IQueryHandler<GetRepositoryBranchesQuery, GetRepositoryBranchesResponse>
{
    public async ValueTask<GetRepositoryBranchesResponse> Handle(GetRepositoryBranchesQuery query, CancellationToken cancellationToken)
    {
        var repository = await store.Repositories.GetAsync(query.RepositoryId, cancellationToken);
        var laneBranches = new HashSet<string>(StringComparer.Ordinal);
        foreach (var lane in await store.Lanes.Active().ForRepositoryAsync(repository.Id, cancellationToken))
        {
            if (lane is { Kind: LaneKind.Branch, Branch: { } branch })
            {
                laneBranches.Add(branch);
            }
        }

        var branches = await git.In(repository.Path).Branch.ListAsync(cancellationToken);
        return new GetRepositoryBranchesResponse(
            repository.Id,
            repository.BaseBranch,
            [
                .. branches
                    .Select(branch => new RepositoryBranchContract(
                        branch.Name,
                        branch.HeadCommit,
                        string.Equals(branch.Name, repository.BaseBranch, StringComparison.Ordinal),
                        laneBranches.Contains(branch.Name)))
                    .OrderByDescending(branch => branch.IsBase)
                    .ThenBy(branch => branch.IsLane)
                    .ThenBy(branch => branch.Name, StringComparer.Ordinal)
            ]);
    }
}
