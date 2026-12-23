using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Unarchive;

internal sealed class UnarchiveTaskHandler(TaskEditor editor) : ICommandHandler<UnarchiveTaskCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(UnarchiveTaskCommand command, CancellationToken cancellationToken) =>
        await editor.EditAsync(command.TaskId, command.Revision, null, static (_, task, now, _) =>
        {
            if (task.ArchivedAt is null || task.DeletedAt is not null)
            {
                return ValueTask.FromResult(false);
            }

            task.ArchivedAt = null;
            task.StatusChangedAt = now;
            return ValueTask.FromResult(true);
        }, cancellationToken);
}
