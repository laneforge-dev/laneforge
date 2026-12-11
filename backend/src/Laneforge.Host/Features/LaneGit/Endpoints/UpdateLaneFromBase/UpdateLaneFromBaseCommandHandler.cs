using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Host.Features.LaneGit.Services;

namespace Laneforge.Host.Features.LaneGit.Endpoints.UpdateLaneFromBase;

internal sealed class UpdateLaneFromBaseCommandHandler(LaneGitService lanes, IGitWorkspace workspace)
    : ICommandHandler<UpdateLaneFromBaseCommand, LaneGitResultContract>
{
    public async ValueTask<LaneGitResultContract> Handle(UpdateLaneFromBaseCommand command, CancellationToken cancellationToken) =>
        await lanes.RunAsync(
            command.RepositoryId,
            command.LaneId,
            false,
            target => workspace.MergeAsync(target.WorktreePath, target.Repository.BaseBranch, command.KeepConflicts, cancellationToken),
            cancellationToken);
}
