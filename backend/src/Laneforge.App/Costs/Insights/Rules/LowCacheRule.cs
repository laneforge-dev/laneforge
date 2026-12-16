using System.Globalization;
using Laneforge.App.Abstraction.Costs;
using Laneforge.App.Costs.Pricing;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Insights.Rules;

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
            var prompt = input.TokenUsages().Sum(ModelCost.PromptTokens);
            if (input.Usages.Count < MinimumCalls || prompt < MinimumInput)
            {
                continue;
            }

            var cached = input.TokenUsages().Sum(usage => usage.CachedInputTokens);
            var hitRate = (double)cached / prompt;
            if (hitRate >= TargetHitRate)
            {
                continue;
            }

            var missed = prompt * TargetHitRate - cached;
            var savings = context.Pricing.EstimateCacheReadSavings(input.MainModel, missed);
            if (savings is not >= MinimumSavings)
            {
                continue;
            }

            yield return new CostInsight(
                "lowCache",
                prompt >= HighInput ? CostInsightSeverityContract.High : CostInsightSeverityContract.Medium,
                input.Session.SessionId,
                "Low cache use",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Only {hitRate * 100:N0}% of the input came from the cache. Stay on one model per session, and start a new session after changing instructions or MCP setup."),
                new ErrorValues { { "percent", Math.Round(hitRate * 100) } },
                savings,
                true);
        }
    }
}
