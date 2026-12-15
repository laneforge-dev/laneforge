using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Archive;

internal sealed class ArchiveLaneHandler(IUnitOfWorkFactory unitOfWork, LaneViews views, RadarSignals radar, TimeProvider time)
    : ICommandHandler<ArchiveLaneCommand, LaneContract>
{
    public async ValueTask<LaneContract> Handle(ArchiveLaneCommand command, CancellationToken cancellationToken)
    {
        await using var work = unitOfWork.Begin();
        var lane = await work.Store.Lanes.GetActiveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        if (lane.Kind != LaneKind.Branch)
        {
            throw new LaneGitUnavailableException(lane.Id);
        }

        lane.ArchivedAt = time.GetUtcNow();
        work.Store.Lanes.Update(lane);
        await work.CommitAsync(cancellationToken);
        radar.Request(lane.RepositoryId);
        return await views.ToContractAsync(lane, cancellationToken);
    }
}
