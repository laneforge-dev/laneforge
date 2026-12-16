using System.Globalization;
using Laneforge.App.Abstraction.Costs;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Insights.Rules;

internal sealed class CostOutlierRule : ICostInsightRule
{
    public const int MinimumPeers = 3;
    public const double Factor = 2;
    public const double MinimumCost = 1;

    public IEnumerable<CostInsight> Evaluate(CostInsightContext context)
    {
        var groups = context.Sessions
            .Where(input => input.CostUsd > 0)
            .GroupBy(input => input.Session.RepositoryId);

        foreach (var group in groups)
        {
            var sessions = group.ToArray();
            if (sessions.Length < MinimumPeers)
            {
                continue;
            }

            var total = sessions.Sum(input => input.CostUsd);
            foreach (var input in sessions)
            {
                var cost = input.CostUsd;
                var average = (total - cost) / (sessions.Length - 1);
                if (cost < MinimumCost || average <= 0 || cost <= Factor * average)
                {
                    continue;
                }

                var excess = cost - average;
                yield return new CostInsight(
                    "costOutlier",
                    excess >= 10 ? CostInsightSeverityContract.High : CostInsightSeverityContract.Medium,
                    input.Session.SessionId,
                    "Much more expensive than usual",
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"{cost / average:N1} times the average of the other sessions in this repository. Plan the smallest change first and keep the context narrow."),
                    new ErrorValues { { "factor", Math.Round(cost / average, 1) } },
                    null,
                    true);
            }
        }
    }
}
