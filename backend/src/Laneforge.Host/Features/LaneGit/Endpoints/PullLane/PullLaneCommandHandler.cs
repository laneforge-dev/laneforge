using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Host.Features.LaneGit.Services;

namespace Laneforge.Host.Features.LaneGit.Endpoints.PullLane;

internal sealed class PullLaneCommandHandler(LaneGitService lanes, IGitWorkspace workspace)
    : ICommandHandler<PullLaneCommand, LaneGitResultContract>
{
    public async ValueTask<LaneGitResultContract> Handle(PullLaneCommand command, CancellationToken cancellationToken) =>
        await lanes.RunAsync(
            command.RepositoryId,
            command.LaneId,
            false,
            target => workspace.PullAsync(target.WorktreePath, command.KeepConflicts, cancellationToken),
            cancellationToken);
}
