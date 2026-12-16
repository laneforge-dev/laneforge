using Laneforge.App.Workspaces.Repositories;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Models.Status;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.Abort;

internal sealed class AbortLaneOperationHandler(IGit git, LaneGitTargets targets, RepositoryLocks locks, RadarSignals radar)
    : ICommandHandler<AbortLaneOperationCommand, LaneGitResultContract>
{
    public async ValueTask<LaneGitResultContract> Handle(AbortLaneOperationCommand command, CancellationToken cancellationToken)
    {
        var target = await targets.ResolveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        using var lease = await locks.Write.AcquireAsync(target.Repository.Id, cancellationToken);
        targets.EnsureIdle(target);
        var lane = git.In(target.WorktreePath);
        var status = await lane.StatusAsync(new GitStatusOptions(target.Repository.BaseBranch) { IncludeCommitSubjects = false, IncludeOrigin = false }, cancellationToken);
        if (status.Operation == GitOperationKind.None)
        {
            return LaneGitResults.Succeeded(LaneGitTexts.NothingToAbort);
        }

        await lane.AbortAsync(cancellationToken);
        radar.Bump(target.Lane.Id);
        radar.Request(target.Repository.Id);
        return LaneGitResults.Succeeded(status.Operation == GitOperationKind.Rebase ? LaneGitTexts.RebaseAborted : LaneGitTexts.MergeAborted);
    }
}
