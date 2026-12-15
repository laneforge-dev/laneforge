using Laneforge.App.Persistence;

namespace Laneforge.App.Costs.Persistence;

internal sealed class CostModelRow
{
    public string Model { get; set; } = "";

    public double CostUsd { get; set; }

    public double EstimatedUsd { get; set; }

    public long Tokens { get; set; }

    public int Sessions { get; set; }

    public long InputTokens { get; set; }

    public long CachedInputTokens { get; set; }

    public long OutputTokens { get; set; }

    public static CostModelRow Read(ref StoreRowReader row) => new()
    {
        Model = row.Get<string>(0),
        CostUsd = row.Get<double>(1),
        EstimatedUsd = row.Get<double>(2),
        Tokens = row.Get<long>(3),
        Sessions = row.Get<int>(4),
        InputTokens = row.Get<long>(5),
        CachedInputTokens = row.Get<long>(6),
        OutputTokens = row.Get<long>(7)
    };
}
