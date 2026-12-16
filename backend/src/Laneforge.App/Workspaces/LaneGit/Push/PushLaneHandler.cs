using Laneforge.App.Workspaces.Repositories;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Models.Changes;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.Push;

internal sealed class PushLaneHandler(IGit git, LaneGitTargets targets, RepositoryLocks locks, RadarSignals radar)
    : ICommandHandler<PushLaneCommand, LaneGitResultContract>
{
    private const string Origin = "origin";

    public async ValueTask<LaneGitResultContract> Handle(PushLaneCommand command, CancellationToken cancellationToken)
    {
        var target = await targets.ResolveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        using var lease = await locks.Write.AcquireAsync(target.Repository.Id, cancellationToken);
        targets.EnsureIdle(target);
        await git.In(target.WorktreePath).PushAsync(new GitPushRequest(Origin, [target.Branch]) { SetUpstream = true }, cancellationToken);
        radar.Bump(target.Lane.Id);
        radar.Request(target.Repository.Id);
        return LaneGitResults.Succeeded(LaneGitTexts.Pushed(target.Branch, Origin));
    }
}
