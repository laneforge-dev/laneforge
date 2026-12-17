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
}
