using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Persistence;
using Laneforge.App.Workspaces.Lanes;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Events;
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
        if (await work.Store.Repositories.Active().FirstOrDefaultAsync(row => row.Path == location.MainWorktreePath, cancellationToken) is { } existing)
        {
            var main = await work.Store.Lanes.GetMainAsync(existing.Id, cancellationToken);
            return new RegisteredRepository(existing, Mapper.Map(existing, main.Id, await work.Store.RepositoryTaskPrefixes.ForRepositoryAsync(existing.Id, cancellationToken)), false);
        }

        work.Store.Repositories.Add(repository);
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
        work.Events.Add(new LanesChanged());
        var contract = Mapper.Map(repository, mainLane.Id, []);
        work.Events.Publish(new RepositoryAdded(contract));
        return new RegisteredRepository(repository, contract, true);
    }
}
