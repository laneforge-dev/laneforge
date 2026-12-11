using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Host.Features.LaneGit.Services;

namespace Laneforge.Host.Features.LaneGit.Endpoints.ContinueLaneMerge;

internal sealed class ContinueLaneMergeCommandHandler(LaneGitService lanes, IGitWorkspace workspace)
    : ICommandHandler<ContinueLaneMergeCommand, LaneGitResultContract>
{
    public async ValueTask<LaneGitResultContract> Handle(ContinueLaneMergeCommand command, CancellationToken cancellationToken) =>
        await lanes.RunAsync(
            command.RepositoryId,
            command.LaneId,
            true,
            target => workspace.ContinueAsync(target.WorktreePath, cancellationToken),
            cancellationToken);
}
