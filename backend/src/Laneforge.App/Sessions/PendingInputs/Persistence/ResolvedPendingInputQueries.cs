using Laneforge.App.Persistence;
using Laneforge.App.Sessions.PendingInputs.Models;

namespace Laneforge.App.Sessions.PendingInputs.Persistence;

internal static class ResolvedPendingInputQueries
{
    public static Task<bool> ContainsAsync(this IQueryable<ResolvedPendingInputRecord> resolved, Guid pendingInputId, CancellationToken cancellationToken) =>
        resolved.AnyAsync(input => input.Id == pendingInputId, cancellationToken);

    public static Task<IReadOnlyList<ResolvedPendingInputRecord>> NewestResolvedAsync(this IQueryable<ResolvedPendingInputRecord> resolved, Guid? laneId, int limit, CancellationToken cancellationToken)
    {
        var query = laneId is { } lane ? resolved.Where(input => input.LaneId == lane) : resolved;
        return query.OrderByDescending(input => input.ResolvedAt).Take(limit).ToListAsync(cancellationToken);
    }
}
