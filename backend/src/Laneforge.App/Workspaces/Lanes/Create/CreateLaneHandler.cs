using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Persistence.Errors;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Lanes.Publishing;
using Laneforge.App.Workspaces.Repositories;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Repositories;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Create;

internal sealed class CreateLaneHandler(
    ILaneforgeStore store,
    IUnitOfWorkFactory unitOfWork,
    IGit git,
    IRuntimeLocks locks,
    LanePaths paths,
    LanePublisher publisher,
    TimeProvider time) : ICommandHandler<CreateLaneCommand, LaneContract>
{
    public async ValueTask<LaneContract> Handle(CreateLaneCommand command, CancellationToken cancellationToken)
    {
        var repository = await store.Repositories.GetAsync(command.RepositoryId, cancellationToken);
        var baseBranch = command.BaseBranch?.Trim() ?? repository.BaseBranch;
        var startPoint = await git.In(repository.Path).RevParseAsync(baseBranch, cancellationToken)
                         ?? throw new BaseBranchNotFoundException(baseBranch);
        using var lease = await locks.AcquireAsync(new RepositoryWriteLock(repository.Id), cancellationToken);
        if (await store.Lanes.NameTakenAsync(repository.Id, command.Name, cancellationToken))
        {
            throw new LaneAlreadyExistsException(command.Name);
        }

        var now = time.GetUtcNow();
        var lane = new LaneRecord
        {
            Id = Guid.CreateVersion7(now),
            RepositoryId = repository.Id,
            Kind = LaneKind.Branch,
            Status = LaneStatus.Publishing,
            Name = command.Name,
            Branch = paths.BranchFor(command.Name),
            WorktreePath = paths.WorktreeFor(repository, command.Name),
            CreatedAt = now,
            ForkCommit = startPoint
        };

        try
        {
            await using var work = unitOfWork.Begin();
            await work.Git.In(repository.Path).Worktree.AddAsync(new GitWorktreeAdd(lane.WorktreePath, lane.Branch, startPoint), cancellationToken);
            work.Store.Lanes.Add(lane);
            await work.CommitAsync(cancellationToken);
        }
        catch (GitBranchExistsException)
        {
            throw new LaneAlreadyExistsException(command.Name);
        }
        catch (StoreException exception) when (exception.ErrorCode == ErrorCodes.StoreConflict)
        {
            throw new LaneAlreadyExistsException(command.Name);
        }

        return await publisher.PublishAsync(repository, lane, cancellationToken)
               ?? throw new LanePublishPendingException(lane.Id);
    }
}
