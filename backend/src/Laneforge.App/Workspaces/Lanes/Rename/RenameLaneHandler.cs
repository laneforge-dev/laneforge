using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Rename;

internal sealed class RenameLaneHandler(IUnitOfWorkFactory unitOfWork, LaneViews views, RadarSignals radar)
    : ICommandHandler<RenameLaneCommand, LaneContract>
{
    public async ValueTask<LaneContract> Handle(RenameLaneCommand command, CancellationToken cancellationToken)
    {
        await using var work = unitOfWork.Begin();
        var lane = await work.Store.Lanes.GetActiveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        if (lane.Kind == LaneKind.Main)
        {
            throw new LaneMainNotRenamableException(lane.Id);
        }

        var name = LaneNameRules.Normalize(command.Name);
        if (string.Equals(lane.Name, name, StringComparison.Ordinal))
        {
            return await views.ToContractAsync(lane, cancellationToken);
        }

        lane.Name = name;
        work.Store.Lanes.Update(lane);
        await work.CommitAsync(cancellationToken);
        radar.Request(lane.RepositoryId);
        return await views.ToContractAsync(lane, cancellationToken);
    }
}
