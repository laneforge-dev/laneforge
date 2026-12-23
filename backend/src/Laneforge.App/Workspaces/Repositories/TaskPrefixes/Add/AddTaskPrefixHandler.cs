using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Workspaces.Repositories.Exceptions;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.TaskPrefixes.Add;

internal sealed class AddTaskPrefixHandler(IUnitOfWorkFactory unitOfWork, IRuntimeLocks locks, TimeProvider time) : ICommandHandler<AddTaskPrefixCommand, RepositoryContract>
{
    public async ValueTask<RepositoryContract> Handle(AddTaskPrefixCommand command, CancellationToken cancellationToken)
    {
        var prefix = command.Normalized;
        using var lease = await locks.AcquireAsync(new RepositoryWriteLock(command.RepositoryId), cancellationToken);
        await using var work = unitOfWork.Begin();
        var repository = await work.Store.Repositories.GetAsync(command.RepositoryId, cancellationToken);
        var prefixes = new List<RepositoryTaskPrefixRecord>(await work.Store.RepositoryTaskPrefixes.ForRepositoryAsync(repository.Id, cancellationToken));
        if (prefixes.Find(prefix) is null)
        {
            if (await work.Store.RepositoryTaskPrefixes.AnyAsync(row => row.Prefix == prefix, cancellationToken))
            {
                throw new TaskPrefixTakenException(prefix);
            }

            var added = new RepositoryTaskPrefixRecord
            {
                Id = Guid.CreateVersion7(time.GetUtcNow()),
                RepositoryId = repository.Id,
                Prefix = prefix,
                Position = prefixes.Count == 0 ? 0 : prefixes[^1].Position + 1,
                IsDefault = prefixes.Count == 0
            };
            await work.Store.ReviveTaskPrefixAsync(added, cancellationToken);
            await work.CommitAsync(cancellationToken);
            prefixes.Add(added);
        }

        return await work.Store.ToContractAsync(repository, prefixes, cancellationToken);
    }
}
