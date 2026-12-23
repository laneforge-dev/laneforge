using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Restore;

internal sealed class RestoreTaskHandler(TaskEditor editor) : ICommandHandler<RestoreTaskCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(RestoreTaskCommand command, CancellationToken cancellationToken) =>
        await editor.EditAsync(command.TaskId, command.Revision, null, static (_, task, now, _) =>
        {
            if (task.DeletedAt is null)
            {
                return ValueTask.FromResult(false);
            }

            task.DeletedAt = null;
            task.StatusChangedAt = now;
            return ValueTask.FromResult(true);
        }, cancellationToken);
}
