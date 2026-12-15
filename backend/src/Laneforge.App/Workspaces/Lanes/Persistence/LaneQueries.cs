using Laneforge.Contracts.Workspaces.Models;
using Laneforge.App.Persistence;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.Models;

namespace Laneforge.App.Workspaces.Lanes.Persistence;

internal static class LaneQueries
{
    public static IQueryable<LaneRecord> Active(this IQueryable<LaneRecord> lanes) =>
        lanes.Where(lane => lane.Status == LaneStatus.Ready);

    public static async Task<LaneRecord> GetActiveAsync(this IQueryable<LaneRecord> lanes, Guid repositoryId, Guid laneId, CancellationToken cancellationToken) =>
        await lanes.Active().FirstOrDefaultAsync(lane => lane.Id == laneId && lane.RepositoryId == repositoryId, cancellationToken)
        ?? throw new LaneNotFoundException(laneId);

    public static async Task<LaneRecord> GetAsync(this IQueryable<LaneRecord> lanes, Guid laneId, CancellationToken cancellationToken) =>
        await lanes.FirstOrDefaultAsync(lane => lane.Id == laneId, cancellationToken) ?? throw new LaneNotFoundException(laneId);

    public static Task<IReadOnlyList<LaneRecord>> ForRepositoryAsync(this IQueryable<LaneRecord> lanes, Guid repositoryId, CancellationToken cancellationToken) =>
        lanes.Where(lane => lane.RepositoryId == repositoryId).OrderBy(lane => lane.CreatedAt).ToListAsync(cancellationToken);

    public static Task<IReadOnlyList<LaneRecord>> PublishingAsync(this IQueryable<LaneRecord> lanes, CancellationToken cancellationToken) =>
        lanes.Where(lane => lane.Status == LaneStatus.Publishing).ToListAsync(cancellationToken);

    public static Task<bool> NameTakenAsync(this IQueryable<LaneRecord> lanes, Guid repositoryId, string name, CancellationToken cancellationToken) =>
        lanes.AnyAsync(lane => lane.RepositoryId == repositoryId && lane.Name == name && lane.Status != LaneStatus.Deleted, cancellationToken);

    public static async Task<LaneRecord> GetMainAsync(this IQueryable<LaneRecord> lanes, Guid repositoryId, CancellationToken cancellationToken) =>
        await lanes.FirstOrDefaultAsync(lane => lane.RepositoryId == repositoryId && lane.Kind == LaneKind.Main && lane.Status != LaneStatus.Deleted, cancellationToken)
        ?? throw new LaneNotFoundException(repositoryId);

    public static Task<IReadOnlyList<LaneRecord>> MainLanesAsync(this IQueryable<LaneRecord> lanes, CancellationToken cancellationToken) =>
        lanes.Where(lane => lane.Kind == LaneKind.Main && lane.Status == LaneStatus.Ready).ToListAsync(cancellationToken);
}
