using System.Globalization;
using Laneforge.App.Abstraction.Costs;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Insights.Rules;

internal sealed class VerboseResponsesRule : ICostInsightRule
{
    public const string Kind = "verboseResponses";
    public const int MinimumSamples = 3;
    public const double ExcessShare = 1.2;

    public IEnumerable<CostInsight> Evaluate(CostInsightContext context)
    {
        var samples = new Dictionary<ModelOutputKey, OutputSamples>();
        foreach (var input in context.Sessions)
        {
            if (!input.Session.ConciseResponses)
            {
                continue;
            }

            foreach (var usage in input.TokenUsages())
            {
                if (context.Pricing.Normalize(usage.Model) is not { } model)
                {
                    continue;
                }

                var key = new ModelOutputKey(input.Session.AgentId, model);
                var current = samples.GetValueOrDefault(key);
                samples[key] = new OutputSamples(current.Total + usage.OutputTokens, current.Count + 1);
            }
        }

        foreach (var input in context.Sessions)
        {
            if (input.Session.ConciseResponses)
            {
                continue;
            }

            var model = context.Pricing.Normalize(input.MainModel);
            if (model is null
                || !samples.TryGetValue(new ModelOutputKey(input.Session.AgentId, model), out var concise)
                || concise.Count < MinimumSamples
                || concise.Total <= 0)
            {
                continue;
            }

            var usages = input.TokenUsages().Where(usage => context.Pricing.Normalize(usage.Model) == model).ToArray();
            if (usages.Length < MinimumSamples)
            {
                continue;
            }

            var conciseAverage = (double)concise.Total / concise.Count;
            var average = usages.Average(usage => (double)usage.OutputTokens);
            if (average < conciseAverage * ExcessShare)
            {
                continue;
            }

            yield return new CostInsight(
                Kind,
                CostInsightSeverityContract.Low,
                input.Session.SessionId,
                "Responses are longer than needed",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Turns averaged {average:0} output tokens; sessions with concise responses on {model} averaged {conciseAverage:0}."),
                new ErrorValues { { "averageTokens", Math.Round(average) }, { "model", model }, { "conciseTokens", Math.Round(conciseAverage) } },
                null,
                true);
        }
    }
}
