using Laneforge.App.Abstraction.Jobs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Events;
using Laneforge.App.Mappers;
using Laneforge.App.Persistence;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;

namespace Laneforge.App.Workspaces.Lanes.Publishing;

internal sealed partial class LanePublisher(
    ILaneforgeStore store,
    IGit git,
    IPathRules paths,
    RadarSignals radar,
    EventDispatcher events,
    ILogger<LanePublisher> logger) : IJobService
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        foreach (var lane in await store.Lanes.PublishingAsync(cancellationToken))
        {
            var repository = await store.Repositories.FindAsync(lane.RepositoryId, cancellationToken);
            if (repository is null)
            {
                continue;
            }

            try
            {
                await PublishAsync(repository, lane, cancellationToken);
            }
            catch (LaneforgeException exception)
            {
                LogPublishFailed(lane.Id, exception);
            }
        }
    }

    public async Task<LaneContract?> PublishAsync(RepositoryRecord repository, LaneRecord lane, CancellationToken cancellationToken)
    {
        if (!await IsFinalizedAsync(repository, lane, cancellationToken))
        {
            return null;
        }

        var laneId = lane.Id;
        await store.Lanes.Where(row => row.Id == laneId && row.Status == LaneStatus.Publishing)
            .ExecuteUpdateAsync(row => row.Status, LaneStatus.Ready, cancellationToken);
        lane.Status = LaneStatus.Ready;
        await events.DispatchAsync(new LanesChanged(), cancellationToken);

        radar.Request(repository.Id);
        return Mapper.Map(lane, repository.BaseBranch, null, deletionPending: false);
    }

    private async Task<bool> IsFinalizedAsync(RepositoryRecord repository, LaneRecord lane, CancellationToken cancellationToken)
    {
        if (lane.WorktreePath is not { } worktreePath)
        {
            return false;
        }

        foreach (var worktree in await git.In(repository.Path).Worktree.ListAsync(cancellationToken))
        {
            if (paths.AreSame(worktree.Path, worktreePath))
            {
                return !worktree.IsLocked && string.Equals(worktree.Branch, lane.Branch, StringComparison.Ordinal);
            }
        }

        return false;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Publishing lane {LaneId} failed; it stays open")]
    private partial void LogPublishFailed(Guid laneId, Exception exception);
}
