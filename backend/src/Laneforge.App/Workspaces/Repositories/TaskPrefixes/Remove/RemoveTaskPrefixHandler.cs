using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Tasks;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Tasks.Persistence;
using Laneforge.App.Workspaces.Repositories.Exceptions;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.TaskPrefixes.Remove;

internal sealed class RemoveTaskPrefixHandler(IUnitOfWorkFactory unitOfWork, IRuntimeLocks locks, TaskViews views, TimeProvider time) : ICommandHandler<RemoveTaskPrefixCommand, RepositoryContract>
{
    public async ValueTask<RepositoryContract> Handle(RemoveTaskPrefixCommand command, CancellationToken cancellationToken)
    {
        using var lease = await locks.AcquireAsync(new RepositoryWriteLock(command.RepositoryId), cancellationToken);
        await using var work = unitOfWork.Begin();
        var repository = await work.Store.Repositories.GetAsync(command.RepositoryId, cancellationToken);
        var prefixes = await work.Store.RepositoryTaskPrefixes.ForRepositoryAsync(repository.Id, cancellationToken);
        var removed = prefixes.Get(command.Normalized);
        IReadOnlyList<TaskItemRecord> moved = [];
        if (removed.IsDefault)
        {
            if (prefixes.Count > 1)
            {
                throw new TaskPrefixIsDefaultException(removed.Prefix);
            }

            if (await work.Store.Tasks.AnyInRepositoryAsync(repository.Id, cancellationToken))
            {
                throw new TaskPrefixInUseException(repository.Id);
            }
        }
        else
        {
            moved = await MoveTasksAsync(work, repository.Id, removed, prefixes.Default()!, cancellationToken);
        }

        work.Store.RetireTaskPrefix(removed);
        foreach (var contract in await views.ToContractsAsync(moved, cancellationToken))
        {
            work.Events.Publish(new TaskUpdated(contract));
        }

        await work.CommitAsync(cancellationToken);
        var remaining = new List<RepositoryTaskPrefixRecord>(prefixes.Count);
        foreach (var prefix in prefixes)
        {
            if (prefix.Id != removed.Id)
            {
                remaining.Add(prefix);
            }
        }

        return await work.Store.ToContractAsync(repository, remaining, cancellationToken);
    }

    private async Task<IReadOnlyList<TaskItemRecord>> MoveTasksAsync(IUnitOfWork work, Guid repositoryId, RepositoryTaskPrefixRecord removed, RepositoryTaskPrefixRecord target, CancellationToken cancellationToken)
    {
        var name = removed.Prefix;
        var tasks = await work.Store.Tasks
            .Where(task => task.RepositoryId == repositoryId && task.Prefix == name)
            .OrderBy(task => task.Number)
            .ToListAsync(cancellationToken);
        if (tasks.Count == 0)
        {
            return [];
        }

        var now = time.GetUtcNow();
        foreach (var task in tasks)
        {
            task.Prefix = target.Prefix;
            task.Number = target.NextNumber;
            target.NextNumber++;
            task.Revision++;
            task.UpdatedAt = now;
            work.Store.Tasks.Update(task);
        }

        work.Store.RepositoryTaskPrefixes.Update(target);
        return tasks;
    }
}
