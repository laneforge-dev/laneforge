using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Models;
using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.App.Tasks.CheckItem;

[ScopedService]
internal sealed class TaskItemChecker(TaskEditor editor)
{
    public Task<TaskContract> SetAsync(Guid taskId, int index, bool isChecked, Guid? sessionId, CancellationToken cancellationToken) =>
        editor.EditAsync(taskId, null, sessionId, (_, task, _, _) =>
        {
            TaskEditor.RequireActive(task);
            if (!TaskChecklist.TrySet(task.Description, index, isChecked, out var updated))
            {
                throw new TaskChecklistItemNotFoundException(task.Id, index);
            }

            if (ReferenceEquals(updated, task.Description))
            {
                return ValueTask.FromResult(false);
            }

            task.Description = updated;
            return ValueTask.FromResult(true);
        }, cancellationToken);
}
