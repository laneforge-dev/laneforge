using Laneforge.App.Persistence;

namespace Laneforge.App.Costs.Persistence;

internal sealed class CostBucketRow
{
    public string Key { get; set; } = "";

    public string? Label { get; set; }

    public double CostUsd { get; set; }

    public double EstimatedUsd { get; set; }

    public long Tokens { get; set; }

    public int Sessions { get; set; }

    public double? CodexCredits { get; set; }

    public bool Removed { get; set; }

    public static CostBucketRow Read(ref StoreRowReader row) => new()
    {
        Key = row.Get<string>(0),
        Label = row.GetString(1) ?? row.Get<string>(0),
        CostUsd = row.Get<double>(2),
        EstimatedUsd = row.Get<double>(3),
        Tokens = row.Get<long>(4),
        Sessions = row.Get<int>(5)
    };

    public static CostBucketRow ReadRepository(ref StoreRowReader row)
    {
        var bucket = Read(ref row);
        bucket.Removed = row.Get<bool>(6);
        return bucket;
    }
}
