using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Persistence;
using Laneforge.App.Tasks.Retention;
using Laneforge.Common.Abstraction.Runtime;
using Mediator;

namespace Laneforge.App.Tasks.Purge;

internal sealed class PurgeTaskHandler(IUnitOfWorkFactory units, IRuntimeLocks locks) : ICommandHandler<PurgeTaskCommand>
{
    public async ValueTask<Unit> Handle(PurgeTaskCommand command, CancellationToken cancellationToken)
    {
        using var lease = await locks.AcquireAsync(new TaskWriteLock(command.TaskId), cancellationToken);
        await using var work = units.Begin();
        var task = await work.Store.Tasks.GetAsync(command.TaskId, cancellationToken);
        if (task.DeletedAt is null)
        {
            throw new TaskNotInTrashException(task.Id);
        }

        await TaskPurge.RemoveAsync(work, [task], cancellationToken);
        await work.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
