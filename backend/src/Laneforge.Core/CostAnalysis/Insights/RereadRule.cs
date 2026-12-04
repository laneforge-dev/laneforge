using System.Globalization;
using Laneforge.Core.Abstraction.CostAnalysis;
using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.CostAnalysis.Insights;

internal sealed class RereadRule : ICostInsightRule
{
    public const int MinimumExtraReads = 5;
    public const int TokensPerRead = 600;

    public IEnumerable<CostInsight> Evaluate(CostInsightContext context)
    {
        foreach (var input in context.Sessions)
        {
            var counts = SessionActivity.ReadFilePaths(input)
                .GroupBy(path => path, StringComparer.Ordinal)
                .Select(group => (Path: group.Key, Count: group.Count()))
                .Where(entry => entry.Count > 1)
                .OrderByDescending(entry => entry.Count)
                .ToArray();
            var extra = counts.Sum(entry => entry.Count - 1);
            if (extra < MinimumExtraReads)
            {
                continue;
            }

            var top = counts[0];
            var savings = context.Pricing.EstimateStandardInput(
                SessionActivity.MainModel(input),
                extra * TokensPerRead);

            yield return new CostInsight(
                "rereads",
                extra > 30 ? CostInsightSeverity.High : extra > 10 ? CostInsightSeverity.Medium : CostInsightSeverity.Low,
                input.Session.Id,
                "Re-reads the same files",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Read {Path.GetFileName(top.Path)} {top.Count} times, {extra} extra reads in total. Point it at the lines or function it needs."),
                savings,
                false);
        }
    }
}
