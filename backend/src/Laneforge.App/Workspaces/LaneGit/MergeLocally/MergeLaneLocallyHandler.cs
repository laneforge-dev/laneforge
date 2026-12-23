using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Workspaces.Lanes.Merged;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Models.Changes;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.MergeLocally;

internal sealed class MergeLaneLocallyHandler(
    IGit git,
    IUnitOfWorkFactory unitOfWork,
    LaneGitTargets targets,
    IRuntimeLocks locks,
    RadarSignals radar,
    TimeProvider time) : ICommandHandler<MergeLaneLocallyCommand, LaneGitResultContract>
{
    public async ValueTask<LaneGitResultContract> Handle(MergeLaneLocallyCommand command, CancellationToken cancellationToken)
    {
        var target = await targets.ResolveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        var repository = target.Repository;
        using var lease = await locks.AcquireAsync(new RepositoryWriteLock(repository.Id), cancellationToken);
        targets.EnsureIdle(target);
        var check = await git.In(repository.Path).CheckLocalMergeAsync(target.BaseBranch, target.Branch, cancellationToken);
        if (LaneGitTexts.Blocker(check.Blocker, target.BaseBranch) is { } blocker)
        {
            return LaneGitResults.Failed(blocker);
        }

        GitMergeResult result;
        await using (var work = unitOfWork.Begin())
        {
            result = await work.Git.In(repository.Path).MergeAsync(new GitMergeRequest(target.Branch, GitMergeMode.NoFastForward) { Message = $"Merge {target.Branch} into {target.BaseBranch}" }, cancellationToken);
            if (result.Outcome != GitMergeOutcome.Conflicts)
            {
                var lane = await work.Store.Lanes.GetAsync(target.Lane.Id, cancellationToken);
                if (lane.MergedAt is null)
                {
                    lane.MergedAt = time.GetUtcNow();
                    work.Events.Add(new LaneMerged(lane.Id));
                }

                work.Store.Lanes.Update(lane);
                await work.CommitAsync(cancellationToken);
            }
        }

        radar.Bump(target.Lane.Id);
        radar.Request(repository.Id);
        return result.Outcome == GitMergeOutcome.Conflicts
            ? LaneGitResults.Conflict(result.ConflictedFiles, null)
            : LaneGitResults.Succeeded(LaneGitTexts.MergedLocally(target.Branch, target.BaseBranch));
    }
}
