using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Lanes;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Repositories;

namespace Laneforge.App.Workspaces.Repositories;

internal static class RepositoryRegistration
{
    public static async Task<RegisteredRepository> AddAsync(IUnitOfWork work, GitRepositoryLocation location, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var repository = new RepositoryRecord
        {
            Id = Guid.CreateVersion7(now),
            Path = location.MainWorktreePath,
            Name = Path.GetFileName(Path.TrimEndingDirectorySeparator(location.MainWorktreePath)),
            BaseBranch = location.BaseBranch,
            RegisteredAt = now
        };
        if (!await work.Store.Repositories.AddIfMissingAsync(repository, cancellationToken))
        {
            var existing = await work.Store.Repositories.GetActiveByPathAsync(location.MainWorktreePath, cancellationToken);
            var main = await work.Store.Lanes.GetMainAsync(existing.Id, cancellationToken);
            return new RegisteredRepository(existing, main.Id, false);
        }

        var mainLane = new LaneRecord
        {
            Id = Guid.CreateVersion7(now),
            RepositoryId = repository.Id,
            Kind = LaneKind.Main,
            Status = LaneStatus.Ready,
            Name = LaneNameRules.MainLaneName,
            WorktreePath = repository.Path,
            CreatedAt = now
        };
        work.Store.Lanes.Add(mainLane);
        return new RegisteredRepository(repository, mainLane.Id, true);
    }
}
