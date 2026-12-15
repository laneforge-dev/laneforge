using Laneforge.Agents.Models.Events;

namespace Laneforge.App.Costs.Pricing;

internal static class ModelCost
{
    public const double LongCacheWriteFactor = 1.6;

    private const double PerMillion = 1_000_000d;

    public static long PromptTokens(AgentUsage usage) => usage.InputTokens + usage.CachedInputTokens + usage.CacheWriteTokens;

    public static ModelRates RatesFor(ModelPrice price, AgentUsage usage) =>
        price.LongContext is { } longContext && PromptTokens(usage) > longContext.Threshold ? longContext : price;

    public static double Compute(ModelRates rates, AgentUsage usage)
    {
        var cacheWrite = rates.CacheWrite ?? rates.Input;
        var cacheRead = rates.CacheRead ?? rates.Input;
        var longWrites = Math.Clamp(usage.CacheWriteLongTokens, 0, usage.CacheWriteTokens);
        var cost = usage.InputTokens * rates.Input
                   + usage.CachedInputTokens * cacheRead
                   + (usage.CacheWriteTokens - longWrites) * cacheWrite
                   + longWrites * cacheWrite * LongCacheWriteFactor
                   + usage.OutputTokens * rates.Output;
        return cost / PerMillion;
    }

    public static double PerToken(double ratePerMillion) => ratePerMillion / PerMillion;
}
