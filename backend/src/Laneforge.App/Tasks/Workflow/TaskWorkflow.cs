using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Tasks.Persistence;
using Laneforge.App.Workspaces.Lanes.Models;

namespace Laneforge.App.Tasks.Workflow;

[ScopedService]
internal sealed class TaskWorkflow(ILaneforgeStore store, TaskEditor editor, TaskRanking ranking)
{
    public async Task AdvanceLaneTaskAsync(Guid laneId, TaskItemStatus target, CancellationToken cancellationToken)
    {
        foreach (var link in await store.TaskLanes.ForLaneAsync(laneId, cancellationToken))
        {
            await AdvanceAsync(link.TaskId, target, cancellationToken);
        }
    }

    public async Task AdvanceAsync(Guid taskId, TaskItemStatus target, CancellationToken cancellationToken) =>
        await editor.EditAsync(taskId, null, null, async (work, task, now, token) =>
        {
            if (!TaskStatusFlow.CanAdvance(task, target))
            {
                return false;
            }

            if (target == TaskItemStatus.Done && !await AllLanesFinishedAsync(work, task.Id, token))
            {
                return false;
            }

            task.Status = target;
            task.StatusChangedAt = now;
            task.Rank = await ranking.TopAsync(target, task.Id, token);
            return true;
        }, cancellationToken);

    private static async Task<bool> AllLanesFinishedAsync(IUnitOfWork work, Guid taskId, CancellationToken cancellationToken)
    {
        var links = await work.Store.TaskLanes.Where(link => link.TaskId == taskId).ToListAsync(cancellationToken);
        var laneIds = new List<Guid>(links.Count);
        foreach (var link in links)
        {
            laneIds.Add(link.LaneId);
        }

        var lanes = await work.Store.Lanes.Where(lane => laneIds.Contains(lane.Id)).ToListAsync(cancellationToken);
        var merged = false;
        foreach (var lane in lanes)
        {
            if (lane.MergedAt is not null)
            {
                merged = true;
                continue;
            }

            if (lane.ArchivedAt is null && lane.Status is not (LaneStatus.Deleting or LaneStatus.Deleted))
            {
                return false;
            }
        }

        return merged;
    }
}
