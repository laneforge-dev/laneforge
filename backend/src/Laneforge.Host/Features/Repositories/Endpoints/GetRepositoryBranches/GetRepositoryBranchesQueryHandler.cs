using Laneforge.Contracts.Features.Repositories.Endpoints.GetRepositoryBranches;
using Laneforge.Contracts.Features.Repositories.Models;
using Laneforge.Host.Features.Repositories.Extensions;

namespace Laneforge.Host.Features.Repositories.Endpoints.GetRepositoryBranches;

internal sealed class GetRepositoryBranchesQueryHandler(ILaneforgeDatabase database, IGitRepositoryReader gitReader)
    : IQueryHandler<GetRepositoryBranchesQuery, GetRepositoryBranchesResponse>
{
    public async ValueTask<GetRepositoryBranchesResponse> Handle(GetRepositoryBranchesQuery query, CancellationToken cancellationToken)
    {
        var repository = await database.Repositories.GetRequiredAsync(query.RepositoryId, cancellationToken);
        var laneBranches = (await database.Lanes.ForRepository(repository.Id).ToListAsync(cancellationToken))
            .Select(lane => lane.Branch)
            .ToHashSet(StringComparer.Ordinal);
        var branches = await gitReader.GetLocalBranchesAsync(repository.Path, cancellationToken);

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
