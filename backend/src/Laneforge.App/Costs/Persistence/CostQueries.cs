using Laneforge.App.Costs.Models;
using Laneforge.App.Persistence;

namespace Laneforge.App.Costs.Persistence;

internal static class CostQueries
{
    public static async Task<DateTimeOffset?> LastBookedAsync(this IQueryable<CostRecord> records, Guid sessionId, CancellationToken cancellationToken) =>
        (await records.Where(record => record.SessionId == sessionId).OrderByDescending(record => record.OccurredAt).FirstOrDefaultAsync(cancellationToken))?.OccurredAt;

    public static Task<long> LastSequenceAsync(this IQueryable<CostRecord> records, Guid sessionId, CancellationToken cancellationToken) =>
        records.Where(record => record.SessionId == sessionId)
            .OrderByDescending(record => record.EventSequence)
            .Select(record => record.EventSequence)
            .FirstValueOrDefaultAsync(cancellationToken);
}
