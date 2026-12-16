using System.Globalization;
using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Costs;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Insights.Rules;

internal sealed class SmallerModelRule : ICostInsightRule
{
    public const string ReferenceModel = "claude-sonnet-5-5";
    public const int MinimumCalls = 5;
    public const long MaximumAverageOutput = 400;
    public const double MinimumSavings = 0.5;

    private static readonly string[] LargeModels = ["claude-opus", "claude-fable", "claude-mythos"];
    private static readonly AgentUsage EmptyUsage = new(null, 0, 0, 0, 0, 0, 0, null, null, null, null, null);

    public IEnumerable<CostInsight> Evaluate(CostInsightContext context)
    {
        if (context.Pricing.EstimateAs(ReferenceModel, EmptyUsage) is null)
        {
            yield break;
        }

        foreach (var input in context.Sessions)
        {
            var model = context.Pricing.Normalize(input.MainModel);
            if (model is null
                || !LargeModels.Any(prefix => model.StartsWith(prefix, StringComparison.Ordinal))
                || input.Usages.Count < MinimumCalls
                || input.EditCount() > 0
                || input.TokenUsages().Average(usage => usage.OutputTokens) > MaximumAverageOutput)
            {
                continue;
            }

            var cheaper = input.TokenUsages().Sum(usage => context.Pricing.EstimateAs(ReferenceModel, usage) ?? 0);
            var savings = input.CostUsd - cheaper;
            if (savings < MinimumSavings)
            {
                continue;
            }

            yield return new CostInsight(
                "smallerModel",
                CostInsightSeverityContract.Low,
                input.Session.SessionId,
                "A smaller model would likely do",
                string.Create(CultureInfo.InvariantCulture, $"Short answers and no edits on {model}. Sonnet would have cost about ${cheaper:N2}."),
                new ErrorValues { { "model", model }, { "costUsd", Math.Round(cheaper, 2) } },
                savings,
                false);
        }
    }
}
