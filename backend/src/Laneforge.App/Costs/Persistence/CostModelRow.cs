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
}
