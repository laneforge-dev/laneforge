using Laneforge.App.Costs.Budgets.Models;
using Laneforge.App.Costs.Insights;
using Laneforge.App.Costs.Persistence;
using Laneforge.App.Costs.Report;
using Laneforge.App.Costs.Yield;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static CostSummaryContract Map(
        CostReportData data,
        IReadOnlyList<CostSessionInput> inputs,
        IReadOnlyDictionary<Guid, LaneYieldContract> laneYields,
        CostYieldSummary yield,
        IReadOnlyList<CostInsight> insights,
        IReadOnlyList<BudgetStatusContract> budgets,
        BudgetSettings budgetSettings,
        IReadOnlyList<OptimizationComparison> optimizations,
        string? pricesAsOf,
        CostReportRange range)
    {
        var titles = new Dictionary<Guid, string>(data.Sessions.Count);
        foreach (var row in data.Sessions)
        {
            titles[row.SessionId] = SessionTitle(row);
        }

        var mainModels = new Dictionary<Guid, string?>(inputs.Count);
        foreach (var input in inputs)
        {
            mainModels[input.Session.SessionId] = input.MainModel;
        }

        return new CostSummaryContract(
            range.From,
            range.To,
            data.Credits,
            data.Totals.CostUsd,
            data.Totals.EstimatedUsd,
            data.Totals.Tokens,
            data.Totals.CachedInputTokens,
            data.Totals.UnpricedTokens,
            data.UnpricedModels,
            pricesAsOf,
            Map(data.Days),
            Map(data.Repositories),
            [.. data.Lanes.Select(row => Map(row) with { Yield = LaneYield(row, laneYields) })],
            Map(data.Models),
            [
                .. data.Sessions.Select(row => new CostBucketContract(
                    row.SessionId.ToString(),
                    titles[row.SessionId],
                    row.CostUsd,
                    row.EstimatedUsd,
                    row.Tokens,
                    1,
                    null,
                    yield.Sessions.GetValueOrDefault(row.SessionId, LaneYieldContract.Ambiguous)))
            ],
            [.. insights.Select(insight => Map(insight, insight.SessionId is { } id ? titles.GetValueOrDefault(id) : null))],
            budgets,
            Map(budgetSettings),
            [.. optimizations.Select(optimization => Map(optimization))],
            Map(yield),
            range.Hourly ? Map(data.Hours) : [],
            [
                .. data.Sessions
                    .Select(row => new CostSessionContract(
                        row.SessionId,
                        titles[row.SessionId],
                        row.RepositoryId,
                        row.AgentId.Value,
                        mainModels.GetValueOrDefault(row.SessionId),
                        row.Tokens,
                        row.CostUsd,
                        Map(yield.Sessions.TryGetValue(row.SessionId, out var sessionYield) ? sessionYield : (LaneYieldContract?)null),
                        row.DeletedAt is not null))
                    .OrderByDescending(row => row.CostUsd)
                    .ThenBy(row => row.AgentId)
            ],
            new CostPeriodTotalsContract(range.PreviousFrom, range.From, data.Previous.CostUsd, data.Previous.Tokens),
            CostOptimizations.RetryCostUsd(inputs),
            CostOptimizations.OneShotEditRate(inputs));
    }

    private static string SessionTitle(CostSessionRow row) => string.IsNullOrWhiteSpace(row.Title) ? CostReportLabels.UntitledAgent : row.Title;

    private static LaneYieldContract LaneYield(CostBucketRow row, IReadOnlyDictionary<Guid, LaneYieldContract> laneYields) =>
        Guid.TryParse(row.Key, out var laneId) ? laneYields.GetValueOrDefault(laneId, LaneYieldContract.Ambiguous) : LaneYieldContract.Ambiguous;
}
