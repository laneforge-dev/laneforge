using Laneforge.App.Persistence;

namespace Laneforge.App.Costs.Persistence;

internal sealed class CostGroupRow
{
    public string SessionId { get; set; } = "";

    public string RepositoryId { get; set; } = "";

    public string LaneId { get; set; } = "";

    public string? Model { get; set; }

    public string Bucket { get; set; } = "";

    public double CostUsd { get; set; }

    public double EstimatedUsd { get; set; }

    public long InputTokens { get; set; }

    public long CachedInputTokens { get; set; }

    public long CacheWriteTokens { get; set; }

    public long OutputTokens { get; set; }

    public long UnpricedTokens { get; set; }

    public bool HasUnpriced { get; set; }

    public long Tokens => InputTokens + CachedInputTokens + CacheWriteTokens + OutputTokens;

    public static CostGroupRow Read(ref StoreRowReader row) => new()
    {
        SessionId = row.Get<string>(0),
        RepositoryId = row.Get<string>(1),
        LaneId = row.Get<string>(2),
        Model = row.GetString(3),
        Bucket = row.Get<string>(4),
        CostUsd = row.Get<double>(5),
        EstimatedUsd = row.Get<double>(6),
        InputTokens = row.Get<long>(7),
        CachedInputTokens = row.Get<long>(8),
        CacheWriteTokens = row.Get<long>(9),
        OutputTokens = row.Get<long>(10),
        UnpricedTokens = row.Get<long>(11),
        HasUnpriced = row.Get<bool>(12)
    };
}
