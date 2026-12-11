namespace Laneforge.Host.Features.Radar.Extensions;

internal static class LaneStoreExtensions
{
    extension(ILaneforgeDatabase database)
    {
        internal async Task RecordHeadAsync(StoredLane lane, string headCommit, CancellationToken cancellationToken)
        {
            var stored = await database.Lanes.FindAsync(lane.Id, cancellationToken);
            if (stored is null || stored.LastHeadCommit != lane.LastHeadCommit)
            {
                return;
            }

            database.Lanes.Update(stored with
            {
                ForkCommit = stored.ForkCommit ?? lane.ForkCommit,
                LastHeadCommit = headCommit
            });
            await database.SaveChangesAsync(cancellationToken);
        }

        internal async Task MarkMergedAsync(Guid repositoryId, string branch, DateTimeOffset mergedAt, CancellationToken cancellationToken)
        {
            var lanes = await database.Lanes.ForRepository(repositoryId).ToListAsync(cancellationToken);
            var stored = lanes.FirstOrDefault(lane => lane.Branch == branch);
            if (stored is null || stored.MergedAt is not null)
            {
                return;
            }

            database.Lanes.Update(stored with { MergedAt = mergedAt });
            await database.SaveChangesAsync(cancellationToken);
        }
    }
}
