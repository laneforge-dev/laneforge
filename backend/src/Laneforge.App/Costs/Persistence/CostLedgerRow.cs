using Laneforge.App.Persistence;

namespace Laneforge.App.Costs.Persistence;

internal sealed class CostLedgerRow
{
    public long Bucket { get; set; }

    public double CostUsd { get; set; }

    public static CostLedgerRow Read(ref StoreRowReader row) => new()
    {
        Bucket = row.Get<long>(0),
        CostUsd = row.Get<double>(1)
    };
}
