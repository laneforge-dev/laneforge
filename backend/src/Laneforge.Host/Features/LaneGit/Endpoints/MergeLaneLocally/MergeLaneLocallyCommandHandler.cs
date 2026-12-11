using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Host.Features.LaneGit.Services;

namespace Laneforge.Host.Features.LaneGit.Endpoints.MergeLaneLocally;

internal sealed class MergeLaneLocallyCommandHandler(LaneGitService lanes, IGitWorkspace workspace)
    : ICommandHandler<MergeLaneLocallyCommand, LaneGitResultContract>
{
    public async ValueTask<LaneGitResultContract> Handle(MergeLaneLocallyCommand command, CancellationToken cancellationToken) =>
        await lanes.RunAsync(
            command.RepositoryId,
            command.LaneId,
            false,
            target => workspace.MergeIntoCheckoutAsync(target.Repository.Path, target.Repository.BaseBranch, target.Branch, cancellationToken),
            cancellationToken);
}
