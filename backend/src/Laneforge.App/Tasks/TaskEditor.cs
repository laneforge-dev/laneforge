using Laneforge.App.Abstraction.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Tasks.Persistence;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.App.Tasks;

[ScopedService]
internal sealed class TaskEditor(IUnitOfWorkFactory unitOfWork, IRuntimeLocks locks, TaskViews views, IClientEventPublisher events, TimeProvider time)
{
    public async Task<TaskContract> EditAsync(Guid taskId, long? expectedRevision, Guid? sessionId, TaskEdit edit, CancellationToken cancellationToken)
    {
        using var lease = await locks.AcquireAsync(new TaskWriteLock(taskId), cancellationToken);
        TaskItemRecord task;
        await using (var work = unitOfWork.Begin())
        {
            task = await work.Store.Tasks.GetAsync(taskId, cancellationToken);
            if (expectedRevision is { } expected && task.Revision != expected)
            {
                throw new TaskRevisionConflictException(task.Id, expected, await views.ToContractAsync(task, cancellationToken));
            }

            var now = time.GetUtcNow();
            if (!await edit(work, task, now, cancellationToken))
            {
                return await views.ToContractAsync(task, cancellationToken);
            }

            task.Revision++;
            task.UpdatedAt = now;
            task.UpdatedBySessionId = sessionId;
            work.Store.Tasks.Update(task);
            await work.CommitAsync(cancellationToken);
        }

        var contract = await views.ToContractAsync(task, cancellationToken);
        Publish(events, task, contract);
        return contract;
    }

    public static void Publish(IClientEventPublisher events, TaskItemRecord task, TaskContract contract)
    {
        if (task.ArchivedAt is null && task.DeletedAt is null)
        {
            events.Publish(new TaskUpdated(contract));
        }
        else
        {
            events.Publish(new TaskRemoved(task.Id, task.RepositoryId));
        }
    }

    public static void RequireActive(TaskItemRecord task)
    {
        if (task.ArchivedAt is not null || task.DeletedAt is not null)
        {
            throw new TaskNotEditableException(task.Id);
        }
    }
}
