using Laneforge.App.Abstraction.Jobs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Workspaces.Lanes.Deletions.Persistence;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Workspaces.Lanes.Deletions;

internal sealed partial class LaneDeletionProcessor(
    ILaneforgeStore store,
    IUnitOfWorkFactory unitOfWork,
    LaneDeletionPlanner planner,
    LaneCleanup cleanup,
    IRuntimeLocks locks,
    RadarSignals radar,
    IOptions<LaneDeletionOptions> options,
    TimeProvider time,
    ILogger<LaneDeletionProcessor> logger) : IJobService
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        foreach (var deletion in await store.LaneDeletions.OpenAsync(cancellationToken))
        {
            try
            {
                if (deletion.Status == LaneDeletionStatus.Waiting && !await DecideAsync(deletion, cancellationToken))
                {
                    continue;
                }

                using var lease = await locks.AcquireAsync(new RepositoryWriteLock(deletion.RepositoryId), cancellationToken);
                await cleanup.FinishAsync(deletion, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogRetry(deletion.Id, exception);
                await RecordFailureAsync(deletion, exception, cancellationToken);
            }
        }
    }

    private async Task<bool> DecideAsync(LaneDeletionRecord deletion, CancellationToken cancellationToken)
    {
        var lane = await store.Lanes.GetAsync(deletion.LaneId, cancellationToken);
        var plan = await planner.PlanAsync(lane, cancellationToken);
        var now = time.GetUtcNow();
        if (!await planner.IsIdleAsync(plan, options.Value.QuietWindow, now, cancellationToken))
        {
            return false;
        }

        using (await locks.AcquireAsync(new LaneDeletionLock(lane.Id), cancellationToken))
        await using (var work = unitOfWork.Begin())
        {
            if (await work.Store.LaneDeletions.ForLaneAsync(lane.Id, cancellationToken) is not { Status: LaneDeletionStatus.Waiting } current || current.Id != deletion.Id)
            {
                return false;
            }

            var row = await work.Store.Lanes.GetAsync(lane.Id, cancellationToken);
            row.Status = LaneStatus.Deleting;
            work.Store.Lanes.Update(row);
            deletion.Status = LaneDeletionStatus.Deleting;
            deletion.DecidedAt = now;
            work.Store.LaneDeletions.Update(deletion);
            await work.CommitAsync(cancellationToken);
        }

        radar.Request(deletion.RepositoryId);
        return true;
    }

    private async Task RecordFailureAsync(LaneDeletionRecord deletion, Exception exception, CancellationToken cancellationToken)
    {
        await using var work = unitOfWork.Begin();
        var row = await work.Store.LaneDeletions.FirstOrDefaultAsync(candidate => candidate.Id == deletion.Id, cancellationToken);
        if (row is null)
        {
            return;
        }

        row.Attempts++;
        row.LastError = exception.Message;
        work.Store.LaneDeletions.Update(row);
        await work.CommitAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Lane deletion {DeletionId} will be retried")]
    private partial void LogRetry(Guid deletionId, Exception exception);
}
