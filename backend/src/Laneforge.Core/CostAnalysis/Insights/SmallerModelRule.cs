using System.Globalization;
using Laneforge.Core.Abstraction.CostAnalysis;
using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.CostAnalysis.Insights;

internal sealed class SmallerModelRule : ICostInsightRule
{
    public const string ReferenceModel = "claude-sonnet-5-5";
    public const int MinimumCalls = 5;
    public const long MaximumAverageOutput = 400;
    public const double MinimumSavings = 0.5;

    private static readonly string[] LargeModels = ["claude-opus", "claude-fable", "claude-mythos"];

    public IEnumerable<CostInsight> Evaluate(CostInsightContext context)
    {
        if (context.Pricing.EstimateAs(ReferenceModel, new AgentUsage(null, 0, 0, 0, 0)) is null)
        {
            yield break;
        }

        foreach (var input in context.Sessions)
        {
            var model = context.Pricing.Normalize(SessionActivity.MainModel(input));
            var usages = SessionActivity.Usages(input).ToArray();
            if (model is null
                || !LargeModels.Any(prefix => model.StartsWith(prefix, StringComparison.Ordinal))
                || usages.Length < MinimumCalls
                || SessionActivity.EditCount(input) > 0
                || usages.Average(usage => usage.OutputTokens) > MaximumAverageOutput)
            {
                continue;
            }

            var cheaper = usages.Sum(usage => context.Pricing.EstimateAs(ReferenceModel, usage) ?? 0);
            var savings = input.CostUsd - cheaper;
            if (savings < MinimumSavings)
            {
                continue;
            }

            yield return new CostInsight(
                "smallerModel",
                CostInsightSeverity.Low,
                input.Session.Id,
                "A smaller model would likely do",
                string.Create(CultureInfo.InvariantCulture, $"Short answers and no edits on {model}. Sonnet would have cost about ${cheaper:N2}."),
                savings,
                false);
        }
    }
}
