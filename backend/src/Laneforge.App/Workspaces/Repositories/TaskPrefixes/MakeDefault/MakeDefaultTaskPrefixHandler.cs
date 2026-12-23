using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.TaskPrefixes.MakeDefault;

internal sealed class MakeDefaultTaskPrefixHandler(IUnitOfWorkFactory unitOfWork, IRuntimeLocks locks) : ICommandHandler<MakeDefaultTaskPrefixCommand, RepositoryContract>
{
    public async ValueTask<RepositoryContract> Handle(MakeDefaultTaskPrefixCommand command, CancellationToken cancellationToken)
    {
        using var lease = await locks.AcquireAsync(new RepositoryWriteLock(command.RepositoryId), cancellationToken);
        await using var work = unitOfWork.Begin();
        var repository = await work.Store.Repositories.GetAsync(command.RepositoryId, cancellationToken);
        var prefixes = await work.Store.RepositoryTaskPrefixes.ForRepositoryAsync(repository.Id, cancellationToken);
        var chosen = prefixes.Get(command.Normalized);
        if (!chosen.IsDefault)
        {
            foreach (var prefix in prefixes)
            {
                if (prefix.IsDefault)
                {
                    prefix.IsDefault = false;
                    work.Store.RepositoryTaskPrefixes.Update(prefix);
                }
            }

            chosen.IsDefault = true;
            work.Store.RepositoryTaskPrefixes.Update(chosen);
            await work.CommitAsync(cancellationToken);
        }

        return await work.Store.ToContractAsync(repository, prefixes, cancellationToken);
    }
}
