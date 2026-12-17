using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Jobs;
using Laneforge.App.Workspaces.Lanes.Deletions.Persistence;
using Laneforge.App.Workspaces.Lanes.Deletions.Exceptions;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Deletions.Request;

internal sealed class RequestLaneDeletionHandler(
    ILaneforgeStore store,
    IUnitOfWorkFactory unitOfWork,
    LaneDeletionSessions sessions,
    JobTrigger<LaneDeletionProcessor> processor,
    RadarSignals radar,
    TimeProvider time) : ICommandHandler<RequestLaneDeletionCommand, LaneDeletionResultContract>
{
    public async ValueTask<LaneDeletionResultContract> Handle(RequestLaneDeletionCommand command, CancellationToken cancellationToken)
    {
        var lane = await store.Lanes.GetActiveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        if (lane.Kind == LaneKind.Main)
        {
            throw new LaneDeletionMainLaneException(lane.Id);
        }

        if (await store.LaneDeletions.ForLaneAsync(lane.Id, cancellationToken) is { } existing)
        {
            return new LaneDeletionResultContract(existing.Id, existing.Status);
        }

        var now = time.GetUtcNow();
        var deletion = new LaneDeletionRecord
        {
            Id = Guid.CreateVersion7(now),
            RepositoryId = lane.RepositoryId,
            LaneId = lane.Id,
            Mode = command.Mode,
            Status = LaneDeletionStatus.Waiting,
            RemoveWorktree = command.RemoveWorktree,
            RemoveAgentFiles = command.RemoveAgentFiles,
            RequestedAt = now
        };
        await using (var work = unitOfWork.Begin())
        {
            if (command.Mode == LaneDeletionMode.Now)
            {
                deletion.Status = LaneDeletionStatus.Deleting;
                deletion.DecidedAt = now;
                var row = await work.Store.Lanes.GetAsync(lane.Id, cancellationToken);
                row.Status = LaneStatus.Deleting;
                work.Store.Lanes.Update(row);
            }

            work.Store.LaneDeletions.Add(deletion);
            await sessions.MarkAsync(work, lane.Id, deletion.Id, cancellationToken);
            await work.CommitAsync(cancellationToken);
        }

        processor.Request();
        radar.Request(lane.RepositoryId);
        return new LaneDeletionResultContract(deletion.Id, deletion.Status);
    }
}
