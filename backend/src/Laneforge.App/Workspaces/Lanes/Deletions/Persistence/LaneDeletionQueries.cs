using Laneforge.Contracts.Workspaces.Models;
using Laneforge.App.Persistence;
using Laneforge.App.Workspaces.Lanes.Models;

namespace Laneforge.App.Workspaces.Lanes.Deletions.Persistence;

internal static class LaneDeletionQueries
{
    public static Task<IReadOnlyList<LaneDeletionRecord>> OpenAsync(this IQueryable<LaneDeletionRecord> deletions, CancellationToken cancellationToken) =>
        deletions.OrderBy(deletion => deletion.RequestedAt).ToListAsync(cancellationToken);

    public static Task<LaneDeletionRecord?> ForLaneAsync(this IQueryable<LaneDeletionRecord> deletions, Guid laneId, CancellationToken cancellationToken) =>
        deletions.FirstOrDefaultAsync(deletion => deletion.LaneId == laneId, cancellationToken);

    public static async Task<IReadOnlySet<Guid>> WaitingLaneIdsAsync(this IQueryable<LaneDeletionRecord> deletions, Guid repositoryId, CancellationToken cancellationToken)
    {
        var rows = await deletions.Where(deletion => deletion.RepositoryId == repositoryId && deletion.Status == LaneDeletionStatus.Waiting)
            .ToListAsync(cancellationToken);
        var ids = new HashSet<Guid>(rows.Count);
        foreach (var row in rows)
        {
            ids.Add(row.LaneId);
        }

        return ids;
    }
}
