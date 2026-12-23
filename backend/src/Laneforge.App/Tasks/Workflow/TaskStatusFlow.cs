using Laneforge.App.Tasks.Models;

namespace Laneforge.App.Tasks.Workflow;

internal static class TaskStatusFlow
{
    public static bool CanAdvance(TaskItemRecord task, TaskItemStatus target) =>
        task.ArchivedAt is null
        && task.DeletedAt is null
        && task.Status is not (TaskItemStatus.Done or TaskItemStatus.Cancelled)
        && target > task.Status;
}
