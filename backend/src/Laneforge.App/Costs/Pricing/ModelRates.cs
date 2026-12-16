using System.Text.Json.Serialization;
using Laneforge.Agents.Models.Events;

namespace Laneforge.App.Costs.Pricing;

internal record ModelRates
{
    [JsonPropertyName("input")]
    public double Input { get; init; }

    [JsonPropertyName("output")]
    public double Output { get; init; }

    [JsonPropertyName("cacheWrite")]
    public double? CacheWrite { get; init; }

    [JsonPropertyName("cacheRead")]
    public double? CacheRead { get; init; }

    public double CostOf(AgentUsage usage)
    {
        var cacheWrite = CacheWrite ?? Input;
        var cacheRead = CacheRead ?? Input;
        var longWrites = Math.Clamp(usage.CacheWriteLongTokens, 0, usage.CacheWriteTokens);
        var cost = usage.InputTokens * Input
                   + usage.CachedInputTokens * cacheRead
                   + (usage.CacheWriteTokens - longWrites) * cacheWrite
                   + longWrites * cacheWrite * ModelCost.LongCacheWriteFactor
                   + usage.OutputTokens * Output;
        return ModelCost.PerToken(cost);
    }
}
