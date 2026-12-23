using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Abstraction.Jobs;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Radar;

namespace Laneforge.App.Workspaces.Lanes.Merged;

internal sealed class LaneMergeRecorder(IUnitOfWorkFactory unitOfWork, LaneMergeObservations observations, RadarSignals radar) : IJobService
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var merged = observations.Drain();
        if (merged.Count == 0)
        {
            return;
        }

        var repositories = new HashSet<Guid>();
        await using (var work = unitOfWork.Begin())
        {
            foreach (var observation in merged)
            {
                var lane = await work.Store.Lanes.FirstOrDefaultAsync(row => row.Id == observation.LaneId, cancellationToken);
                if (lane is null || lane.MergedAt is not null || lane.Status == LaneStatus.Deleted)
                {
                    continue;
                }

                lane.MergedAt = observation.MergedAt;
                work.Store.Lanes.Update(lane);
                work.Events.Add(new LaneMerged(lane.Id));
                repositories.Add(lane.RepositoryId);
            }

            await work.CommitAsync(cancellationToken);
        }

        foreach (var repositoryId in repositories)
        {
            radar.Request(repositoryId);
        }
    }
}
