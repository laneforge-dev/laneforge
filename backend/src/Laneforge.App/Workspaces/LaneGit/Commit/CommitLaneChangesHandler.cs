using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Models.Changes;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.Commit;

internal sealed class CommitLaneChangesHandler(IGit git, LaneGitTargets targets, IRuntimeLocks locks, RadarSignals radar)
    : ICommandHandler<CommitLaneChangesCommand, LaneGitResultContract>
{
    public async ValueTask<LaneGitResultContract> Handle(CommitLaneChangesCommand command, CancellationToken cancellationToken)
    {
        var target = await targets.ResolveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        using var lease = await locks.AcquireAsync(new RepositoryWriteLock(target.Repository.Id), cancellationToken);
        targets.EnsureIdle(target);
        var committed = await git.In(target.WorktreePath).CommitAsync(new GitCommitRequest(command.Message, command.Paths), cancellationToken);
        radar.Bump(target.Lane.Id);
        radar.Request(target.Repository.Id);
        return LaneGitResults.Succeeded(LaneGitTexts.Committed(committed.Sha));
    }
}
