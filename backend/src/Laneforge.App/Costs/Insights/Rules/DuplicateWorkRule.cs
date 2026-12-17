using System.Globalization;
using Laneforge.App.Abstraction.Costs;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Insights.Rules;

internal sealed class DuplicateWorkRule(IPathRules pathRules) : ICostInsightRule
{
    public const double MinimumLaneCost = 0.5;

    public IEnumerable<CostInsight> Evaluate(CostInsightContext context)
    {
        foreach (var overlap in context.Overlaps)
        {
            var costs = overlap.WorktreePaths
                .Select(path => context.Sessions
                    .Where(input => input.Session.RepositoryId == overlap.RepositoryId && pathRules.IsSameOrUnder(input.Session.Cwd, path))
                    .Sum(input => input.CostUsd))
                .ToArray();

            if (costs.Length < 2 || costs.Count(cost => cost >= MinimumLaneCost) < 2)
            {
                continue;
            }

            yield return new CostInsight(
                "duplicateWork",
                CostInsightSeverityContract.Medium,
                null,
                "Two lanes pay for the same files",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{string.Join(" and ", overlap.LaneNames)} change {overlap.Files} of the same files and cost ${costs.Sum():N2} together. Merge one first or split the work."),
                new ErrorValues { { "lanes", string.Join(", ", overlap.LaneNames) }, { "files", overlap.Files }, { "costUsd", Math.Round(costs.Sum(), 2) } },
                null,
                true);
        }
    }
}
