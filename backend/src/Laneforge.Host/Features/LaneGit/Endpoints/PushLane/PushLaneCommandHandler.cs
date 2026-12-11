using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Host.Features.LaneGit.Services;

namespace Laneforge.Host.Features.LaneGit.Endpoints.PushLane;

internal sealed class PushLaneCommandHandler(LaneGitService lanes, IGitWorkspace workspace)
    : ICommandHandler<PushLaneCommand, LaneGitResultContract>
{
    public async ValueTask<LaneGitResultContract> Handle(PushLaneCommand command, CancellationToken cancellationToken) =>
        await lanes.RunAsync(
            command.RepositoryId,
            command.LaneId,
            false,
            target => workspace.PushAsync(target.WorktreePath, target.Branch, cancellationToken),
            cancellationToken);
}
