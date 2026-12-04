using System.Globalization;
using Laneforge.Core.Abstraction.CostAnalysis;
using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.CostAnalysis.Insights;

internal sealed class LowCacheRule : ICostInsightRule
{
    public const int MinimumCalls = 5;
    public const long MinimumInput = 75_000;
    public const double TargetHitRate = 0.8;
    public const long HighInput = 500_000;
    public const double MinimumSavings = 0.5;

    public IEnumerable<CostInsight> Evaluate(CostInsightContext context)
    {
        foreach (var input in context.Sessions)
        {
            var usages = SessionActivity.Usages(input).ToArray();
            var prompt = usages.Sum(context.Pricing.PromptTokens);
            if (usages.Length < MinimumCalls || prompt < MinimumInput)
            {
                continue;
            }

            var cached = usages.Sum(usage => usage.CachedInputTokens);
            var hitRate = (double)cached / prompt;
            if (hitRate >= TargetHitRate)
            {
                continue;
            }

            var missed = prompt * TargetHitRate - cached;
            var savings = context.Pricing.EstimateCacheReadSavings(SessionActivity.MainModel(input), missed);
            if (savings < MinimumSavings)
            {
                continue;
            }

            yield return new CostInsight(
                "lowCache",
                prompt >= HighInput ? CostInsightSeverity.High : CostInsightSeverity.Medium,
                input.Session.Id,
                "Low cache use",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Only {hitRate * 100:N0}% of the input came from the cache. Stay on one model per session, and start a new session after changing instructions or MCP setup."),
                savings,
                true);
        }
    }
}
