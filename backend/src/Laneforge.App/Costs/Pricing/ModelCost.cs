using Laneforge.Agents.Models.Events;

namespace Laneforge.App.Costs.Pricing;

internal static class ModelCost
{
    public const double LongCacheWriteFactor = 1.6;

    private const double PerMillion = 1_000_000d;

    public static long PromptTokens(AgentUsage usage) => usage.InputTokens + usage.CachedInputTokens + usage.CacheWriteTokens;

    public static double PerToken(double ratePerMillion) => ratePerMillion / PerMillion;
}
