using Laneforge.App.Costs.Models;

namespace Laneforge.App.Costs.Persistence;

internal static class CostQueries
{
    public static IQueryable<CostRecord> InRange(this IQueryable<CostRecord> records, DateTimeOffset from, DateTimeOffset to)
    {
        var start = from.ToUniversalTime();
        var end = to.ToUniversalTime();
        return records.Where(record => record.OccurredAt >= start && record.OccurredAt < end);
    }

    public static IQueryable<CostRecord> ForSessions(this IQueryable<CostRecord> records, IReadOnlyCollection<Guid> sessionIds, DateTimeOffset from, DateTimeOffset to) =>
        records.InRange(from, to).Where(record => sessionIds.Contains(record.SessionId));
}
