using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Tasks.Persistence;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Labels.Create;

internal sealed class CreateTaskLabelHandler(IUnitOfWorkFactory unitOfWork, TimeProvider time) : ICommandHandler<CreateTaskLabelCommand, TaskLabelContract>
{
    public async ValueTask<TaskLabelContract> Handle(CreateTaskLabelCommand command, CancellationToken cancellationToken)
    {
        await using var work = unitOfWork.Begin();
        await work.Store.Repositories.GetAsync(command.RepositoryId, cancellationToken);
        var name = command.Name!.Trim();
        if (await work.Store.TaskLabels.NameTakenAsync(command.RepositoryId, name, Guid.Empty, cancellationToken))
        {
            throw new TaskLabelNameTakenException(name);
        }

        var label = new TaskLabelRecord
        {
            Id = Guid.CreateVersion7(time.GetUtcNow()),
            RepositoryId = command.RepositoryId,
            Name = name,
            Color = command.Color!.Trim()
        };
        work.Store.TaskLabels.Add(label);
        await work.CommitAsync(cancellationToken);
        return Mapper.Map(label);
    }
}
