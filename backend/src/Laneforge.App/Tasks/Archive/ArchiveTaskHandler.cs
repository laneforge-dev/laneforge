using Laneforge.App.Tasks.Exceptions;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Archive;

internal sealed class ArchiveTaskHandler(TaskEditor editor) : ICommandHandler<ArchiveTaskCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(ArchiveTaskCommand command, CancellationToken cancellationToken) =>
        await editor.EditAsync(command.TaskId, command.Revision, null, static (_, task, now, _) =>
        {
            if (task.DeletedAt is not null)
            {
                throw new TaskNotEditableException(task.Id);
            }

            if (task.ArchivedAt is not null)
            {
                return ValueTask.FromResult(false);
            }

            task.ArchivedAt = now;
            return ValueTask.FromResult(true);
        }, cancellationToken);
}
