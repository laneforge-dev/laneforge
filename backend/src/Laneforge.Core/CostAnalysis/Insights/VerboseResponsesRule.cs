using System.Globalization;
using Laneforge.Core.Abstraction.CostAnalysis;
using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.CostAnalysis.Insights;

internal sealed class VerboseResponsesRule : ICostInsightRule
{
    public const string Kind = "verboseResponses";
    public const int MinimumSamples = 3;
    public const double ExcessShare = 1.2;

    public IEnumerable<CostInsight> Evaluate(CostInsightContext context)
    {
        var concise = context.Sessions
            .Where(input => input.Session.ConciseResponses)
            .SelectMany(input => SessionActivity.Usages(input).Select(usage => (input.Session.Vendor, Model: context.Pricing.Normalize(usage.Model), usage.OutputTokens)))
            .Where(row => row.Model is not null)
            .GroupBy(row => (row.Vendor, row.Model))
            .Where(group => group.Count() >= MinimumSamples)
            .ToDictionary(group => group.Key, group => group.Average(row => (double)row.OutputTokens));

        foreach (var input in context.Sessions.Where(input => !input.Session.ConciseResponses))
        {
            var model = context.Pricing.Normalize(SessionActivity.MainModel(input));
            var usages = SessionActivity.Usages(input).Where(usage => context.Pricing.Normalize(usage.Model) == model).ToArray();
            if (model is null
                || usages.Length < MinimumSamples
                || !concise.TryGetValue((input.Session.Vendor, model), out var conciseAverage)
                || conciseAverage <= 0)
            {
                continue;
            }

            var average = usages.Average(usage => (double)usage.OutputTokens);
            if (average < conciseAverage * ExcessShare)
            {
                continue;
            }

            yield return new CostInsight(
                Kind,
                CostInsightSeverity.Low,
                input.Session.Id,
                "Responses are longer than needed",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Turns averaged {average:0} output tokens; sessions with concise responses on {model} averaged {conciseAverage:0}."),
                null,
                true);
        }
    }
}
