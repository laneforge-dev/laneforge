using Laneforge.Core.Git.Exceptions;
using Laneforge.Core.Lanes;
using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.Repositories.Extensions;

namespace Laneforge.Host.Features.Radar.Endpoints.CreateLane;

internal sealed class CreateLaneCommandHandler(
    ILaneforgeDatabase database,
    IGitRepositoryReader gitReader,
    LaneManager laneManager,
    ConflictRadarService radarService) : ICommandHandler<CreateLaneCommand, LaneContract>
{
    private const string BranchLanePrefix = "branch:";

    public async ValueTask<LaneContract> Handle(CreateLaneCommand command, CancellationToken cancellationToken)
    {
        var repository = await database.Repositories.GetRequiredAsync(command.RepositoryId, cancellationToken);
        var baseBranch = command.BaseBranch?.Trim() ?? repository.BaseBranch;
        if (await gitReader.FindBranchCommitAsync(repository.Path, baseBranch, cancellationToken) is null)
        {
            throw new BaseBranchNotFoundException(baseBranch);
        }

        var lane = await laneManager.CreateAsync(repository, command.Name, baseBranch, cancellationToken);
        var laneId = BranchLanePrefix + lane.Branch;
        var snapshot = await radarService.RefreshAsync(repository.ToRadarRepository(), cancellationToken);
        return snapshot.Lanes.FirstOrDefault(candidate => candidate.Id == laneId)
               ?? new LaneContract(
                   laneId,
                   lane.Branch,
                   LaneKindContract.Worktree,
                   lane.Branch,
                   lane.WorktreePath,
                   false,
                   lane.ForkCommit ?? string.Empty,
                   0,
                   0,
                   false,
                   [],
                   null,
                   null);
    }
}
