using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments.Persistence;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Tasks.Persistence;

namespace Laneforge.App.Tasks.Retention;

internal static class TaskPurge
{
    public static async Task RemoveAsync(IUnitOfWork work, IReadOnlyList<TaskItemRecord> tasks, CancellationToken cancellationToken)
    {
        var ids = new List<Guid>(tasks.Count);
        foreach (var task in tasks)
        {
            ids.Add(task.Id);
        }

        foreach (var assignment in await work.Store.TaskLabelAssignments.ForTasksAsync(ids, cancellationToken))
        {
            work.Store.TaskLabelAssignments.Remove(assignment);
        }

        foreach (var link in await work.Store.TaskLanes.ForTasksAsync(ids, cancellationToken))
        {
            work.Store.TaskLanes.Remove(link);
        }

        foreach (var attachment in await work.Store.TaskAttachmentLinksAsync(ids, cancellationToken))
        {
            work.Store.TaskAttachments.Remove(attachment);
        }

        foreach (var task in tasks)
        {
            work.Store.Tasks.Remove(task);
        }
    }
}
