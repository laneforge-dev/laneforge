using System.Globalization;
using Laneforge.App.Abstraction.Costs;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Insights.Rules;

internal sealed class LongContextPriceRule : ICostInsightRule
{
    public const double MinimumPremium = 1;

    public IEnumerable<CostInsight> Evaluate(CostInsightContext context)
    {
        foreach (var input in context.Sessions)
        {
            var calls = 0;
            var premium = 0d;
            long threshold = 0;
            foreach (var usage in input.TokenUsages())
            {
                if (context.Pricing.LongContextPremium(usage) is not { } longContext)
                {
                    continue;
                }

                calls++;
                threshold = longContext.Threshold;
                premium += longContext.PremiumUsd;
            }

            if (premium < MinimumPremium)
            {
                continue;
            }

            yield return new CostInsight(
                "longContextPrice",
                premium > 20 ? CostInsightSeverityContract.High : premium > 5 ? CostInsightSeverityContract.Medium : CostInsightSeverityContract.Low,
                input.Session.SessionId,
                "Paid the long-context price",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{calls} calls crossed the long-context price line, ${premium:N2} extra. Compact or start fresh before the prompt passes {threshold / 1000:N0}k tokens."),
                new ErrorValues { { "calls", calls }, { "premiumUsd", Math.Round(premium, 2) }, { "thresholdTokens", threshold } },
                premium,
                true);
        }
    }
}
