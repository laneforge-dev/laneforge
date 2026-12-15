using Laneforge.App.Workspaces.Repositories;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Changes;
using Laneforge.Git.Models.Status;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.Pull;

internal sealed class PullLaneHandler(IGit git, LaneGitTargets targets, RepositoryLocks locks, RadarSignals radar)
    : ICommandHandler<PullLaneCommand, LaneGitResultContract>
{
    public async ValueTask<LaneGitResultContract> Handle(PullLaneCommand command, CancellationToken cancellationToken)
    {
        var target = await targets.ResolveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        using var lease = await locks.Write.AcquireAsync(target.Repository.Id, cancellationToken);
        targets.EnsureIdle(target);
        var lane = git.In(target.WorktreePath);
        var status = await lane.StatusAsync(new GitStatusOptions(target.Repository.BaseBranch) { IncludeCommitSubjects = false, IncludeOrigin = false }, cancellationToken);
        if (status.Operation != GitOperationKind.None)
        {
            throw new GitOperationInProgressException(target.WorktreePath, status.Operation);
        }

        if (status.Upstream is null)
        {
            throw new GitUpstreamMissingException(target.Branch);
        }

        var result = await lane.PullAsync(cancellationToken);
        radar.Bump(target.Lane.Id);
        radar.Request(target.Repository.Id);
        return result.Outcome == GitMergeOutcome.Conflicts
            ? LaneGitResults.Conflict(result.ConflictedFiles, ConflictPrompt.ForPull(status.Upstream.Name, result.ConflictedFiles))
            : LaneGitResults.From(result);
    }
}
