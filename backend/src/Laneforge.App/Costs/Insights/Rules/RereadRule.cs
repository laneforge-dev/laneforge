using System.Globalization;
using Laneforge.App.Abstraction.Costs;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Insights.Rules;

internal sealed class RereadRule : ICostInsightRule
{
    public const int MinimumExtraReads = 5;
    public const int TokensPerRead = 600;

    public IEnumerable<CostInsight> Evaluate(CostInsightContext context)
    {
        foreach (var input in context.Sessions)
        {
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var path in input.ReadFilePaths())
            {
                counts[path] = counts.GetValueOrDefault(path) + 1;
            }

            var extra = 0;
            string? topPath = null;
            var topCount = 0;
            foreach (var (path, count) in counts)
            {
                if (count <= 1)
                {
                    continue;
                }

                extra += count - 1;
                if (count > topCount || (count == topCount && string.CompareOrdinal(path, topPath) < 0))
                {
                    topPath = path;
                    topCount = count;
                }
            }

            if (extra < MinimumExtraReads || topPath is null)
            {
                continue;
            }

            var savings = context.Pricing.EstimateStandardInput(input.MainModel, extra * TokensPerRead);
            yield return new CostInsight(
                "rereads",
                extra > 30 ? CostInsightSeverityContract.High : extra > 10 ? CostInsightSeverityContract.Medium : CostInsightSeverityContract.Low,
                input.Session.SessionId,
                "Re-reads the same files",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Read {Path.GetFileName(topPath)} {topCount} times, {extra} extra reads in total. Point it at the lines or function it needs."),
                new ErrorValues { { "file", Path.GetFileName(topPath) }, { "count", topCount }, { "extra", extra } },
                savings,
                false);
        }
    }
}
