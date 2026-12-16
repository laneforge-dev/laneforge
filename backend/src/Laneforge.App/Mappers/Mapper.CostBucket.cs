using Laneforge.App.Costs.Persistence;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static CostBucketContract Map(CostBucketRow row) =>
        new(row.Key, row.Label, row.CostUsd, row.EstimatedUsd, row.Tokens, row.Sessions, row.CodexCredits, Removed: row.Removed);

    public static CostBucketContract[] Map(IReadOnlyList<CostBucketRow> rows)
    {
        var buckets = new CostBucketContract[rows.Count];
        for (var index = 0; index < rows.Count; index++)
        {
            buckets[index] = Map(rows[index]);
        }

        return buckets;
    }
}
