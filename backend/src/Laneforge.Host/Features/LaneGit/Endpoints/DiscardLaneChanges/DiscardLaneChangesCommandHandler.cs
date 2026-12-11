using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Host.Features.LaneGit.Services;

namespace Laneforge.Host.Features.LaneGit.Endpoints.DiscardLaneChanges;

internal sealed class DiscardLaneChangesCommandHandler(LaneGitService lanes, IGitWorkspace workspace)
    : ICommandHandler<DiscardLaneChangesCommand, LaneGitResultContract>
{
    public async ValueTask<LaneGitResultContract> Handle(DiscardLaneChangesCommand command, CancellationToken cancellationToken) =>
        await lanes.RunAsync(
            command.RepositoryId,
            command.LaneId,
            false,
            target => workspace.DiscardAsync(target.WorktreePath, command.Paths, cancellationToken),
            cancellationToken);
}
