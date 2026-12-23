using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mediator;
using Laneforge.App.Persistence;
using Laneforge.App.Persistence.Errors;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Lanes.Publishing;
using Laneforge.App.Workspaces.Repositories;
using Laneforge.App.Workspaces.Repositories.Models;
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
        var chosenBaseBranch = command.BaseBranch?.Trim();
        var baseBranch = chosenBaseBranch ?? repository.BaseBranch;
        var startPoint = await git.In(repository.Path).RevParseAsync(baseBranch, cancellationToken)
                         ?? throw new BaseBranchNotFoundException(baseBranch);
        using var lease = await locks.AcquireAsync(new RepositoryWriteLock(repository.Id), cancellationToken);
        var lanes = await store.Lanes.Where(lane => lane.RepositoryId == repository.Id && lane.Status != LaneStatus.Deleted).ToListAsync(cancellationToken);
        var branch = await ChooseBranchAsync(repository, command, lanes, cancellationToken);
        var now = time.GetUtcNow();
        var lane = new LaneRecord
        {
            Id = Guid.CreateVersion7(now),
            RepositoryId = repository.Id,
            Kind = LaneKind.Branch,
            Status = LaneStatus.Publishing,
            Name = LaneNameRules.Normalize(command.Name),
            Branch = branch,
            WorktreePath = paths.FreeWorktreeFor(repository, branch, WorktreePaths(lanes)),
            BaseBranch = chosenBaseBranch,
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
            throw new LaneAlreadyExistsException(branch);
        }
        catch (StoreException exception) when (exception.ErrorCode == ErrorCodes.StoreConflict)
        {
            throw new LaneAlreadyExistsException(branch);
        }

        return await publisher.PublishAsync(repository, lane, cancellationToken)
               ?? throw new LanePublishPendingException(lane.Id);
    }

    private async Task<string> ChooseBranchAsync(RepositoryRecord repository, CreateLaneCommand command, IReadOnlyList<LaneRecord> lanes, CancellationToken cancellationToken)
    {
        var taken = new HashSet<string>(StringComparer.Ordinal);
        foreach (var existing in await git.In(repository.Path).Branch.ListAsync(cancellationToken))
        {
            taken.Add(existing.Name);
        }

        foreach (var lane in lanes)
        {
            if (lane.Branch is { } laneBranch)
            {
                taken.Add(laneBranch);
            }
        }

        if (!string.IsNullOrWhiteSpace(command.Branch))
        {
            var requested = command.Branch.Trim();
            if (taken.Contains(requested))
            {
                throw new ValidationException([new ValidationFailure(nameof(CreateLaneCommand.Branch), ValidationTexts.BranchTaken)]);
            }

            return requested;
        }

        var seed = string.IsNullOrWhiteSpace(command.BranchSeed) ? command.Name : command.BranchSeed;
        return LaneBranchNames.Unique(paths.BranchPrefix, LaneBranchNames.Slug(seed), taken);
    }

    private static HashSet<string> WorktreePaths(IReadOnlyList<LaneRecord> lanes)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        foreach (var lane in lanes)
        {
            if (lane.WorktreePath is { } path)
            {
                result.Add(path);
            }
        }

        return result;
    }
}
