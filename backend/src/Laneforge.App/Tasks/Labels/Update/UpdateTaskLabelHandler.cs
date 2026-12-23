using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Persistence;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Labels.Update;

internal sealed class UpdateTaskLabelHandler(IUnitOfWorkFactory unitOfWork, TaskLabelChanges changes) : ICommandHandler<UpdateTaskLabelCommand, TaskLabelContract>
{
    public async ValueTask<TaskLabelContract> Handle(UpdateTaskLabelCommand command, CancellationToken cancellationToken)
    {
        var taskIds = new List<Guid>();
        TaskLabelContract result;
        await using (var work = unitOfWork.Begin())
        {
            var label = await work.Store.TaskLabels.GetAsync(command.LabelId, cancellationToken);
            if (command.Name is { } name)
            {
                var trimmed = name.Trim();
                if (await work.Store.TaskLabels.NameTakenAsync(label.RepositoryId, trimmed, label.Id, cancellationToken))
                {
                    throw new TaskLabelNameTakenException(trimmed);
                }

                label.Name = trimmed;
            }

            if (command.Color is { } color)
            {
                label.Color = color.Trim();
            }

            work.Store.TaskLabels.Update(label);
            foreach (var assignment in await work.Store.TaskLabelAssignments.ForLabelAsync(label.Id, cancellationToken))
            {
                taskIds.Add(assignment.TaskId);
            }

            await work.CommitAsync(cancellationToken);
            result = Mapper.Map(label);
        }

        await changes.PublishAsync(taskIds, cancellationToken);
        return result;
    }
}
