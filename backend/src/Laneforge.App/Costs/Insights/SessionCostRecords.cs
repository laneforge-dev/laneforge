using Laneforge.App.Costs.Models;

namespace Laneforge.App.Costs.Insights;

internal sealed record SessionCostRecords(IReadOnlyList<CostRecord> Records)
{
    public IReadOnlyList<CostRecord> Between(DateTimeOffset from, DateTimeOffset to)
    {
        var inRange = new List<CostRecord>(Records.Count);
        foreach (var record in Records)
        {
            if (record.OccurredAt >= from && record.OccurredAt < to)
            {
                inRange.Add(record);
            }
        }

        return inRange;
    }
}
