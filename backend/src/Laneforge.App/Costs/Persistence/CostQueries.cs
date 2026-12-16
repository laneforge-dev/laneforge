using Laneforge.App.Costs.Models;
using Laneforge.App.Persistence;

namespace Laneforge.App.Costs.Persistence;

internal static class CostQueries
{
    public static IQueryable<CostRecord> InRange(this IQueryable<CostRecord> records, DateTimeOffset from, DateTimeOffset to)
    {
        var start = from.ToUniversalTime();
        var end = to.ToUniversalTime();
        return records.Where(record => record.OccurredAt >= start && record.OccurredAt < end);
    }

    public static async Task<DateTimeOffset?> LastBookedAsync(this IQueryable<CostRecord> records, Guid sessionId, CancellationToken cancellationToken) =>
        (await records.Where(record => record.SessionId == sessionId).OrderByDescending(record => record.OccurredAt).FirstOrDefaultAsync(cancellationToken))?.OccurredAt;

    public static Task<long> LastSequenceAsync(this IQueryable<CostRecord> records, Guid sessionId, CancellationToken cancellationToken) =>
        records.Where(record => record.SessionId == sessionId)
            .OrderByDescending(record => record.EventSequence)
            .Select(record => record.EventSequence)
            .FirstValueOrDefaultAsync(cancellationToken);

    public static IQueryable<CostRecord> ForSessions(this IQueryable<CostRecord> records, IReadOnlyCollection<Guid> sessionIds, DateTimeOffset from, DateTimeOffset to) =>
        records.InRange(from, to).Where(record => sessionIds.Contains(record.SessionId));
}
