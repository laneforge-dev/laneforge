using Laneforge.App.Mappers;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Update;

internal sealed class UpdateTaskHandler(TaskEditor editor, TaskLabelAssigner labels) : ICommandHandler<UpdateTaskCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(UpdateTaskCommand command, CancellationToken cancellationToken) =>
        await editor.EditAsync(command.TaskId, command.Revision, null, async (work, task, _, token) =>
        {
            TaskEditor.RequireActive(task);
            if (command.Title is { } title)
            {
                task.Title = title.Trim();
            }

            if (command.Description is { } description)
            {
                task.Description = description;
            }

            if (command.Priority is { } priority)
            {
                task.Priority = Mapper.Map(priority);
            }

            if (command.Labels is { } requested)
            {
                await labels.AssignAsync(work, task, requested, replace: true, token);
            }

            return true;
        }, cancellationToken);
}
