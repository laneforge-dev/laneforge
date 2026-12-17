using Laneforge.App.Abstraction.Costs;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Insights;

[SingletonService]
internal sealed class CostAnalyzer(IEnumerable<ICostInsightRule> rules, IModelPricing pricing)
{
    public const int MaximumPerKind = 3;
    public const int MaximumInsights = 10;

    private readonly ICostInsightRule[] _rules = [.. rules];

    public IReadOnlyList<CostInsight> FindInsights(
        IReadOnlyList<CostSessionInput> sessions,
        IReadOnlyList<CostLaneOverlap> overlaps,
        IReadOnlySet<CostInsightSettingContract> enabledSettings)
    {
        var context = new CostInsightContext(sessions, pricing, overlaps);
        var costs = new Dictionary<Guid, double>(sessions.Count);
        foreach (var input in sessions)
        {
            costs[input.Session.SessionId] = input.CostUsd;
        }

        return
        [
            .. _rules
                .SelectMany(rule => rule.Evaluate(context))
                .Where(insight => CostInsightSettings.For(insight.Kind) is not { } setting || !enabledSettings.Contains(setting))
                .GroupBy(insight => insight.Kind, StringComparer.Ordinal)
                .SelectMany(group => group
                    .OrderByDescending(insight => insight.SavingsUsd ?? 0)
                    .ThenByDescending(insight => insight.SessionId is { } id ? costs.GetValueOrDefault(id) : 0)
                    .Take(MaximumPerKind))
                .OrderByDescending(insight => insight.Severity)
                .ThenByDescending(insight => insight.SavingsUsd ?? 0)
                .ThenBy(insight => insight.Kind, StringComparer.Ordinal)
                .Take(MaximumInsights)
        ];
    }
}
