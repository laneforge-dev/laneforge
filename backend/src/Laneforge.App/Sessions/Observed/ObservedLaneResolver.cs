using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Sessions.Observed;

[SingletonService]
internal sealed class ObservedLaneResolver(IServiceScopeFactory scopes, IPathRules paths, IRuntimeCaches caches)
{
    public async ValueTask<ObservedLaneMatch> MatchAsync(string? cwd, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(cwd))
        {
            return ObservedLaneMatch.None;
        }

        return await caches.GetOrCreateAsync(
            new ObservedLaneKey(paths.Key(cwd)),
            this,
            static (key, resolver, token) => resolver.ResolveAsync(key.Folder.Path, token),
            cancellationToken);
    }

    public void Forget() => caches.Clear<ObservedLaneKey>();

    private async Task<ObservedLaneMatch> ResolveAsync(string cwd, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ILaneforgeStore>();
        var lanes = await store.Lanes.Active().ToListAsync(cancellationToken);
        var repositories = await store.Repositories.Where(repository => repository.DeletedAt == null).ToListAsync(cancellationToken);

        Guid? bestLane = null;
        Guid? bestRepository = null;
        var bestLength = -1;
        foreach (var lane in lanes)
        {
            if (lane.Kind == LaneKind.Main || lane.WorktreePath is not { Length: > 0 } worktree)
            {
                continue;
            }

            var root = paths.Normalize(worktree);
            if (root.Length > bestLength && paths.IsSameOrUnder(cwd, root))
            {
                bestLane = lane.Id;
                bestRepository = lane.RepositoryId;
                bestLength = root.Length;
            }
        }

        if (bestLane is not null)
        {
            return new ObservedLaneMatch(bestRepository, bestLane, PathOf(repositories, bestRepository), SessionImportFolderStateContract.Registered);
        }

        foreach (var repository in repositories)
        {
            if (!paths.IsSameOrUnder(cwd, paths.Normalize(repository.Path)))
            {
                continue;
            }

            foreach (var lane in lanes)
            {
                if (lane.RepositoryId == repository.Id && lane.Kind == LaneKind.Main)
                {
                    return new ObservedLaneMatch(repository.Id, lane.Id, repository.Path, SessionImportFolderStateContract.Registered);
                }
            }
        }

        return ObservedLaneMatch.None;
    }

    private static string? PathOf(IReadOnlyList<Workspaces.Repositories.Models.RepositoryRecord> repositories, Guid? repositoryId)
    {
        foreach (var repository in repositories)
        {
            if (repository.Id == repositoryId)
            {
                return repository.Path;
            }
        }

        return null;
    }
}
