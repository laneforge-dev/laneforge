using Laneforge.App.Persistence;

namespace Laneforge.App.Costs.Persistence;

internal sealed class CostTotalsRow
{
    public static CostTotalsRow Empty { get; } = new();

    public double CostUsd { get; set; }

    public double EstimatedUsd { get; set; }

    public long Tokens { get; set; }

    public long CachedInputTokens { get; set; }

    public long UnpricedTokens { get; set; }

    public static CostTotalsRow Read(ref StoreRowReader row) => new()
    {
        CostUsd = row.Get<double>(0),
        EstimatedUsd = row.Get<double>(1),
        Tokens = row.Get<long>(2),
        CachedInputTokens = row.Get<long>(3),
        UnpricedTokens = row.Get<long>(4)
    };
}
