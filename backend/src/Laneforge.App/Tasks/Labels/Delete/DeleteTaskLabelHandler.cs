using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Tasks.Persistence;
using Mediator;

namespace Laneforge.App.Tasks.Labels.Delete;

internal sealed class DeleteTaskLabelHandler(IUnitOfWorkFactory unitOfWork, TaskLabelChanges changes) : ICommandHandler<DeleteTaskLabelCommand>
{
    public async ValueTask<Unit> Handle(DeleteTaskLabelCommand command, CancellationToken cancellationToken)
    {
        var taskIds = new List<Guid>();
        await using (var work = unitOfWork.Begin())
        {
            var label = await work.Store.TaskLabels.GetAsync(command.LabelId, cancellationToken);
            foreach (var assignment in await work.Store.TaskLabelAssignments.ForLabelAsync(label.Id, cancellationToken))
            {
                taskIds.Add(assignment.TaskId);
                work.Store.TaskLabelAssignments.Remove(assignment);
            }

            work.Store.TaskLabels.Remove(label);
            await work.CommitAsync(cancellationToken);
        }

        await changes.PublishAsync(taskIds, cancellationToken);
        return Unit.Value;
    }
}
