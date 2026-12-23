using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Events;
using Laneforge.App.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Tasks.Persistence;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.App.Tasks.Lanes;

[ScopedService]
internal sealed partial class TaskLaneLinker(
    TaskEditor editor,
    EventDispatcher events,
    ILaneforgeStore store,
    TaskViews views,
    IRuntimeLocks locks,
    ILogger<TaskLaneLinker> logger)
{
    public async Task<TaskContract> LinkAsync(Guid taskId, Guid laneId, CancellationToken cancellationToken)
    {
        TaskLaneLinkResult result;
        using (var lease = await locks.AcquireAsync(new TaskLaneLock(laneId), cancellationToken))
        {
            result = await AddAsync(taskId, laneId, [], cancellationToken);
        }

        return result.Created ? await AnnounceAsync(taskId, laneId, cancellationToken) : result.Task;
    }

    public async Task<IReadOnlyList<TaskLaneLinkResult>> LinkAllAsync(IReadOnlyList<Guid> taskIds, Guid laneId, CancellationToken cancellationToken)
    {
        using var lease = await locks.AcquireAsync(new TaskLaneLock(laneId), cancellationToken);
        var results = new List<TaskLaneLinkResult>(taskIds.Count);
        try
        {
            foreach (var taskId in taskIds)
            {
                results.Add(await AddAsync(taskId, laneId, taskIds, cancellationToken));
            }
        }
        catch
        {
            await UndoAsync(results, laneId);
            throw;
        }

        return results;
    }

    public async Task<TaskContract> AnnounceAsync(Guid taskId, Guid laneId, CancellationToken cancellationToken)
    {
        await events.DispatchAsync(new TaskLaneLinked(taskId, laneId), cancellationToken);
        return await views.ToContractAsync(await store.Tasks.GetAsync(taskId, cancellationToken), cancellationToken);
    }

    public async Task<TaskContract> UnlinkAsync(Guid taskId, Guid laneId, CancellationToken cancellationToken)
    {
        using var lease = await locks.AcquireAsync(new TaskLaneLock(laneId), cancellationToken);
        return await RemoveAsync(taskId, laneId, required: true, cancellationToken);
    }

    private async Task<TaskLaneLinkResult> AddAsync(Guid taskId, Guid laneId, IReadOnlyCollection<Guid> sharedWith, CancellationToken cancellationToken)
    {
        var created = false;
        var position = 0;
        var contract = await editor.EditAsync(taskId, null, null, async (work, task, now, token) =>
        {
            TaskEditor.RequireActive(task);
            var lane = await work.Store.Lanes.GetAsync(laneId, token);
            if (lane.Status == LaneStatus.Deleted)
            {
                throw new LaneNotFoundException(lane.Id);
            }

            if (lane.RepositoryId != task.RepositoryId)
            {
                throw new TaskLaneOtherRepositoryException(lane.Id, task.Id);
            }

            var existing = await work.Store.TaskLanes.ForLaneAsync(lane.Id, token);
            var stale = new List<TaskLaneRecord>(existing.Count);
            foreach (var link in existing)
            {
                if (link.TaskId == task.Id)
                {
                    position = link.Position;
                    return false;
                }

                if (sharedWith.Contains(link.TaskId))
                {
                    continue;
                }

                var owner = await work.Store.Tasks.FirstOrDefaultAsync(row => row.Id == link.TaskId, token);
                if (owner is { ArchivedAt: null, DeletedAt: null })
                {
                    throw new TaskLaneTakenException(lane.Id, link.TaskId);
                }

                stale.Add(link);
            }

            foreach (var link in stale)
            {
                work.Store.TaskLanes.Remove(link);
            }

            position = existing.Count == 0 ? 0 : existing[^1].Position + 1;
            work.Store.TaskLanes.Add(new TaskLaneRecord { LaneId = lane.Id, TaskId = task.Id, Position = position, LinkedAt = now });
            created = true;
            return true;
        }, cancellationToken);

        return new TaskLaneLinkResult(contract, created, position);
    }

    private async Task<TaskContract> RemoveAsync(Guid taskId, Guid laneId, bool required, CancellationToken cancellationToken) =>
        await editor.EditAsync(taskId, null, null, async (work, task, _, token) =>
        {
            var link = await work.Store.TaskLanes.FirstOrDefaultAsync(row => row.LaneId == laneId && row.TaskId == task.Id, token);
            if (link is null)
            {
                return required ? throw new TaskLaneNotLinkedException(laneId, task.Id) : false;
            }

            work.Store.TaskLanes.Remove(link);
            return true;
        }, cancellationToken);

    private async Task UndoAsync(IReadOnlyList<TaskLaneLinkResult> results, Guid laneId)
    {
        foreach (var result in results)
        {
            if (!result.Created)
            {
                continue;
            }

            try
            {
                await RemoveAsync(result.Task.Id, laneId, required: false, CancellationToken.None);
            }
            catch (Exception exception)
            {
                LogUnlinkFailed(result.Task.Id, laneId, exception);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unlinking task {TaskId} from lane {LaneId} after another task could not be linked failed")]
    private partial void LogUnlinkFailed(Guid taskId, Guid laneId, Exception exception);
}
