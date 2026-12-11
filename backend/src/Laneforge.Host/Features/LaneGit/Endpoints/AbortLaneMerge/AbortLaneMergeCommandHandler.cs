using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Host.Features.LaneGit.Services;

namespace Laneforge.Host.Features.LaneGit.Endpoints.AbortLaneMerge;

internal sealed class AbortLaneMergeCommandHandler(LaneGitService lanes, IGitWorkspace workspace)
    : ICommandHandler<AbortLaneMergeCommand, LaneGitResultContract>
{
    public async ValueTask<LaneGitResultContract> Handle(AbortLaneMergeCommand command, CancellationToken cancellationToken) =>
        await lanes.RunAsync(
            command.RepositoryId,
            command.LaneId,
            true,
            target => workspace.AbortAsync(target.WorktreePath, cancellationToken),
            cancellationToken);
}
