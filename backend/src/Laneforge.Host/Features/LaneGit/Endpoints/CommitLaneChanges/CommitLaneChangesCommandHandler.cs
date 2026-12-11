using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Host.Features.LaneGit.Services;

namespace Laneforge.Host.Features.LaneGit.Endpoints.CommitLaneChanges;

internal sealed class CommitLaneChangesCommandHandler(LaneGitService lanes, IGitWorkspace workspace)
    : ICommandHandler<CommitLaneChangesCommand, LaneGitResultContract>
{
    public async ValueTask<LaneGitResultContract> Handle(CommitLaneChangesCommand command, CancellationToken cancellationToken) =>
        await lanes.RunAsync(
            command.RepositoryId,
            command.LaneId,
            false,
            target => workspace.CommitAsync(target.WorktreePath, command.Message, command.Paths, cancellationToken),
            cancellationToken);
}
