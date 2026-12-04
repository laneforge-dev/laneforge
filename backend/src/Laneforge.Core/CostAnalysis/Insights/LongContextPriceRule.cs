using System.Globalization;
using Laneforge.Core.Abstraction.CostAnalysis;
using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.CostAnalysis.Insights;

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
            foreach (var usage in SessionActivity.Usages(input))
            {
                if (context.Pricing.LongContextPremium(usage) is not { } longContext)
                {
                    continue;
                }

                calls++;
                threshold = longContext.Threshold;
                premium += longContext.Premium;
            }

            if (premium < MinimumPremium)
            {
                continue;
            }

            yield return new CostInsight(
                "longContextPrice",
                premium > 20 ? CostInsightSeverity.High : premium > 5 ? CostInsightSeverity.Medium : CostInsightSeverity.Low,
                input.Session.Id,
                "Paid the long-context price",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{calls} calls crossed the long-context price line, ${premium:N2} extra. Compact or start fresh before the prompt passes {threshold / 1000:N0}k tokens."),
                premium,
                true);
        }
    }
}
