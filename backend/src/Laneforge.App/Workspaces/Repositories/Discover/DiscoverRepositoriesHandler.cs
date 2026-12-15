using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Contracts.Workspaces.Responses;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Repositories;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.Discover;

internal sealed class DiscoverRepositoriesHandler(ILaneforgeStore store, IGit git, IPathRules paths)
    : IQueryHandler<DiscoverRepositoriesQuery, DiscoverRepositoriesResponse>
{
    private const int MaxParallelReads = 8;

    public async ValueTask<DiscoverRepositoriesResponse> Handle(DiscoverRepositoriesQuery query, CancellationToken cancellationToken)
    {
        var root = Path.TrimEndingDirectorySeparator(query.Path);
        if (!Directory.Exists(root))
        {
            throw new RepositoryFolderNotFoundException(root);
        }

        var folders = await Task.Run(() => RepositoryFolderWalker.Find(root, cancellationToken), cancellationToken);
        var summaries = new GitRepositorySummary[folders.Count];
        await Parallel.ForAsync(
            0,
            folders.Count,
            new ParallelOptions { MaxDegreeOfParallelism = MaxParallelReads, CancellationToken = cancellationToken },
            async (index, token) => summaries[index] = await git.In(folders[index].Path).SummaryAsync(token));

        var registered = await store.Repositories.OrderedAsync(cancellationToken);
        var seen = new HashSet<string>(paths.PathComparer);
        var discovered = new List<DiscoveredRepositoryContract>(folders.Count);
        for (var index = 0; index < folders.Count; index++)
        {
            var summary = summaries[index];
            if (!seen.Add(summary.Path))
            {
                continue;
            }

            discovered.Add(new DiscoveredRepositoryContract(
                summary.Path,
                Path.GetFileName(Path.TrimEndingDirectorySeparator(summary.Path)),
                folders[index].RelativePath,
                summary.Branch,
                summary.LastCommitAt,
                summary.BaseBranch,
                RegisteredId(registered, summary.Path)));
        }

        discovered.Sort(static (first, second) => StringComparer.OrdinalIgnoreCase.Compare(first.RelativePath, second.RelativePath));
        return new DiscoverRepositoriesResponse(root, RepositoryFolderWalker.MaxDepth, discovered);
    }

    private Guid? RegisteredId(IReadOnlyList<RepositoryRecord> registered, string path)
    {
        foreach (var repository in registered)
        {
            if (paths.AreSame(repository.Path, path))
            {
                return repository.Id;
            }
        }

        return null;
    }
}
