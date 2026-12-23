using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Changes;
using Laneforge.Git.Models.Status;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.UpdateFromBase;

internal sealed class UpdateLaneFromBaseHandler(IGit git, LaneGitTargets targets, IRuntimeLocks locks, RadarSignals radar)
    : ICommandHandler<UpdateLaneFromBaseCommand, LaneGitResultContract>
{
    public async ValueTask<LaneGitResultContract> Handle(UpdateLaneFromBaseCommand command, CancellationToken cancellationToken)
    {
        var target = await targets.ResolveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        using var lease = await locks.AcquireAsync(new RepositoryWriteLock(target.Repository.Id), cancellationToken);
        targets.EnsureIdle(target);
        var lane = git.In(target.WorktreePath);
        var status = await lane.StatusAsync(new GitStatusOptions(target.BaseBranch) { IncludeCommitSubjects = false, IncludeOrigin = false }, cancellationToken);
        if (status.Operation != GitOperationKind.None)
        {
            throw new GitOperationInProgressException(target.WorktreePath, status.Operation);
        }

        var result = await lane.MergeAsync(new GitMergeRequest(target.BaseBranch, GitMergeMode.Default) { Message = $"Merge {target.BaseBranch} into {target.Branch}" }, cancellationToken);
        radar.Bump(target.Lane.Id);
        radar.Request(target.Repository.Id);
        return result.Outcome == GitMergeOutcome.Conflicts
            ? LaneGitResults.Conflict(result.ConflictedFiles, ConflictPrompt.ForUpdate(target.BaseBranch, result.ConflictedFiles))
            : LaneGitResults.From(result);
    }
}
