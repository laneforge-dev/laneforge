using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Delete;

internal sealed class DeleteTaskHandler(TaskEditor editor) : ICommandHandler<DeleteTaskCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(DeleteTaskCommand command, CancellationToken cancellationToken) =>
        await editor.EditAsync(command.TaskId, command.Revision, null, static (_, task, now, _) =>
        {
            if (task.DeletedAt is not null)
            {
                return ValueTask.FromResult(false);
            }

            task.DeletedAt = now;
            return ValueTask.FromResult(true);
        }, cancellationToken);
}
