using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Tasks.Retention;
using Mediator;

namespace Laneforge.App.Tasks.EmptyTrash;

internal sealed class EmptyTaskTrashHandler(IUnitOfWorkFactory units) : ICommandHandler<EmptyTaskTrashCommand, int>
{
    public async ValueTask<int> Handle(EmptyTaskTrashCommand command, CancellationToken cancellationToken)
    {
        var removed = 0;
        int count;
        do
        {
            await using var work = units.Begin();
            var trashed = command.RepositoryId is { } repositoryId
                ? work.Store.Tasks.Where(task => task.DeletedAt != null && task.RepositoryId == repositoryId)
                : work.Store.Tasks.Where(task => task.DeletedAt != null);
            var batch = await trashed.Take(TaskRetention.BatchSize).ToListAsync(cancellationToken);
            count = batch.Count;
            if (count == 0)
            {
                break;
            }

            await TaskPurge.RemoveAsync(work, batch, cancellationToken);
            await work.CommitAsync(cancellationToken);
            removed += count;
        }
        while (count == TaskRetention.BatchSize);

        return removed;
    }
}
