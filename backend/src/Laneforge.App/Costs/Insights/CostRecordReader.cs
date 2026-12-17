using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Costs.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Costs.Insights;

[ScopedService]
internal sealed class CostRecordReader(IStoreSqlReader sql, IRuntimeCaches caches)
{
    public ValueTask<SessionCostRecords> ReadAsync(SessionCostRecordsKey key, CancellationToken cancellationToken) =>
        caches.GetOrCreateAsync(key, sql, LoadAsync, cancellationToken);

    private static async Task<SessionCostRecords> LoadAsync(SessionCostRecordsKey key, IStoreSqlReader sql, CancellationToken cancellationToken)
    {
        StoreParameter[] parameters = [new("@session_id", key.SessionId)];
        return new SessionCostRecords(await sql.QueryAsync(CostReportSql.Records, parameters, CostRecordRow.Read, cancellationToken));
    }
}
