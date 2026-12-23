using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.Discard;

internal sealed class DiscardLaneChangesHandler(IGit git, LaneGitTargets targets, IRuntimeLocks locks, RadarSignals radar)
    : ICommandHandler<DiscardLaneChangesCommand, LaneGitResultContract>
{
    public async ValueTask<LaneGitResultContract> Handle(DiscardLaneChangesCommand command, CancellationToken cancellationToken)
    {
        var target = await targets.ResolveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        using var lease = await locks.AcquireAsync(new RepositoryWriteLock(target.Repository.Id), cancellationToken);
        targets.EnsureIdle(target);
        await git.In(target.WorktreePath).RestoreAsync(command.Paths, cancellationToken);
        radar.Bump(target.Lane.Id);
        radar.Request(target.Repository.Id);
        return LaneGitResults.Succeeded(LaneGitTexts.Discarded(command.Paths.Count));
    }
}
