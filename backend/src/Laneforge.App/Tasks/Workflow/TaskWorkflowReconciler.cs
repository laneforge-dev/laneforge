using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Abstraction.Startup;
using Laneforge.App.Persistence;
using Laneforge.App.Startup;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Tasks.Persistence;

namespace Laneforge.App.Tasks.Workflow;

internal sealed class TaskWorkflowReconciler(ILaneforgeStore store, TaskWorkflow workflow) : IStartupRecovery
{
    public StartupRecoveryStage Stage => StartupRecoveryStage.Workspaces;

    public async Task RecoverAsync(CancellationToken cancellationToken)
    {
        var open = await store.Tasks.Active()
            .Where(task => task.Status == TaskItemStatus.Backlog || task.Status == TaskItemStatus.Todo || task.Status == TaskItemStatus.InProgress || task.Status == TaskItemStatus.Review)
            .ToListAsync(cancellationToken);
        if (open.Count == 0)
        {
            return;
        }

        var byId = new Dictionary<Guid, TaskItemRecord>(open.Count);
        var taskIds = new List<Guid>(open.Count);
        foreach (var task in open)
        {
            byId[task.Id] = task;
            taskIds.Add(task.Id);
        }

        var links = await store.TaskLanes.ForTasksAsync(taskIds, cancellationToken);
        if (links.Count == 0)
        {
            return;
        }

        var mergedAt = await MergedAtAsync(links, cancellationToken);
        var targets = new Dictionary<Guid, TaskItemStatus>();
        foreach (var link in links)
        {
            var task = byId[link.TaskId];
            if (Missed(task, link, mergedAt) is { } status && (!targets.TryGetValue(task.Id, out var current) || status > current))
            {
                targets[task.Id] = status;
            }
        }

        foreach (var (taskId, target) in targets)
        {
            await workflow.AdvanceAsync(taskId, target, cancellationToken);
        }
    }

    private async Task<Dictionary<Guid, DateTimeOffset>> MergedAtAsync(IReadOnlyList<TaskLaneRecord> links, CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, DateTimeOffset>();
        for (var start = 0; start < links.Count; start += TaskQueries.BatchSize)
        {
            var batch = new List<Guid>(Math.Min(TaskQueries.BatchSize, links.Count - start));
            for (var index = start; index < links.Count && index < start + TaskQueries.BatchSize; index++)
            {
                batch.Add(links[index].LaneId);
            }

            foreach (var lane in await store.Lanes.Where(lane => batch.Contains(lane.Id) && lane.MergedAt != null).ToListAsync(cancellationToken))
            {
                result[lane.Id] = lane.MergedAt!.Value;
            }
        }

        return result;
    }

    private static TaskItemStatus? Missed(TaskItemRecord task, TaskLaneRecord link, Dictionary<Guid, DateTimeOffset> mergedAt)
    {
        if (mergedAt.TryGetValue(link.LaneId, out var merged) && merged > task.StatusChangedAt)
        {
            return TaskItemStatus.Done;
        }

        return link.LinkedAt > task.StatusChangedAt ? TaskItemStatus.InProgress : null;
    }
}
