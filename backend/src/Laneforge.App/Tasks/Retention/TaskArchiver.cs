using Laneforge.App.Abstraction.Events;
using Laneforge.App.Abstraction.Jobs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Tasks.Persistence;
using Laneforge.Contracts.Events;

namespace Laneforge.App.Tasks.Retention;

internal sealed class TaskArchiver(IUnitOfWorkFactory units, IClientEventPublisher events, TimeProvider time) : IJobService
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        int count;
        do
        {
            var now = time.GetUtcNow();
            var removed = new List<TaskRemoved>();
            await using (var work = units.Begin())
            {
                var batch = await work.Store.Tasks.ArchivableAsync(now - TaskRetention.KeepClosed, TaskRetention.BatchSize, cancellationToken);
                count = batch.Count;
                foreach (var task in batch)
                {
                    task.ArchivedAt = now;
                    task.UpdatedAt = now;
                    task.Revision++;
                    work.Store.Tasks.Update(task);
                    removed.Add(new TaskRemoved(task.Id, task.RepositoryId));
                }

                await work.CommitAsync(cancellationToken);
            }

            foreach (var message in removed)
            {
                events.Publish(message);
            }
        }
        while (count == TaskRetention.BatchSize);
    }
}
