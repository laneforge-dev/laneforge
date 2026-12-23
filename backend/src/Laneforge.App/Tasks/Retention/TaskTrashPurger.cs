using Laneforge.App.Abstraction.Jobs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Tasks.Persistence;

namespace Laneforge.App.Tasks.Retention;

internal sealed class TaskTrashPurger(IUnitOfWorkFactory units, TimeProvider time) : IJobService
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        int count;
        do
        {
            await using var work = units.Begin();
            var batch = await work.Store.Tasks.PurgeableAsync(time.GetUtcNow() - TaskRetention.KeepDeleted, TaskRetention.BatchSize, cancellationToken);
            count = batch.Count;
            if (count == 0)
            {
                return;
            }

            await TaskPurge.RemoveAsync(work, batch, cancellationToken);
            await work.CommitAsync(cancellationToken);
        }
        while (count == TaskRetention.BatchSize);
    }
}
