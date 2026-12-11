using Laneforge.Contracts.Features.Repositories.Endpoints.DiscoverRepositories;
using Laneforge.Contracts.Features.Repositories.Models;
using Laneforge.Core.Git;

namespace Laneforge.Host.Features.Repositories.Endpoints.DiscoverRepositories;

internal sealed class DiscoverRepositoriesQueryHandler(
    RepositoryDiscovery discovery,
    ILaneforgeDatabase database,
    IPathRules pathRules) : IQueryHandler<DiscoverRepositoriesQuery, DiscoverRepositoriesResponse>
{
    public async ValueTask<DiscoverRepositoriesResponse> Handle(DiscoverRepositoriesQuery query, CancellationToken cancellationToken)
    {
        var root = Path.TrimEndingDirectorySeparator(query.Path);
        var discovered = await discovery.DiscoverAsync(root, cancellationToken);
        var registered = await database.Repositories.OrderByName().ToListAsync(cancellationToken);

        return new DiscoverRepositoriesResponse(
            root,
            RepositoryDiscovery.MaxDepth,
            [
                .. discovered.Select(repository => new DiscoveredRepositoryContract(
                    repository.Path,
                    Path.GetFileName(repository.Path),
                    repository.RelativePath,
                    repository.Branch,
                    repository.LastCommitAt,
                    repository.BaseBranch,
                    registered.FirstOrDefault(stored => pathRules.AreSame(stored.Path, repository.Path))?.Id))
            ]);
    }
}
