using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Unarchive;

internal sealed class UnarchiveLaneHandler(IUnitOfWorkFactory unitOfWork, LaneViews views, RadarSignals radar)
    : ICommandHandler<UnarchiveLaneCommand, LaneContract>
{
    public async ValueTask<LaneContract> Handle(UnarchiveLaneCommand command, CancellationToken cancellationToken)
    {
        await using var work = unitOfWork.Begin();
        var lane = await work.Store.Lanes.GetActiveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        if (lane.Kind != LaneKind.Branch)
        {
            throw new LaneGitUnavailableException(lane.Id);
        }

        lane.ArchivedAt = null;
        work.Store.Lanes.Update(lane);
        await work.CommitAsync(cancellationToken);
        radar.Request(lane.RepositoryId);
        return await views.ToContractAsync(lane, cancellationToken);
    }
}
