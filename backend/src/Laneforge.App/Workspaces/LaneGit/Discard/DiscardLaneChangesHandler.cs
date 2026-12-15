using Laneforge.App.Workspaces.Repositories;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.Discard;

internal sealed class DiscardLaneChangesHandler(IGit git, LaneGitTargets targets, RepositoryLocks locks, RadarSignals radar)
    : ICommandHandler<DiscardLaneChangesCommand, LaneGitResultContract>
{
    public async ValueTask<LaneGitResultContract> Handle(DiscardLaneChangesCommand command, CancellationToken cancellationToken)
    {
        var target = await targets.ResolveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        using var lease = await locks.Write.AcquireAsync(target.Repository.Id, cancellationToken);
        targets.EnsureIdle(target);
        await git.In(target.WorktreePath).RestoreAsync(command.Paths, cancellationToken);
        radar.Bump(target.Lane.Id);
        radar.Request(target.Repository.Id);
        return LaneGitResults.Succeeded($"Discarded changes in {command.Paths.Count} file(s).");
    }
}
