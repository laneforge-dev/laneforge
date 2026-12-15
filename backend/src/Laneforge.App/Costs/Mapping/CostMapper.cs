using Laneforge.App.Costs.Budgets.Models;
using Laneforge.App.Costs.Insights;
using Laneforge.App.Costs.Persistence;
using Laneforge.App.Costs.Report;
using Laneforge.App.Costs.Yield;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Mapping;

internal static class CostMapper
{
    public static BudgetSettingsContract ToContract(BudgetSettings settings) =>
        new(
            settings.DailyUsd,
            settings.DailyAtLimit,
            settings.WeeklyUsd,
            settings.WeeklyAtLimit,
            settings.MonthlyUsd,
            settings.MonthlyAtLimit,
            settings.PerAgentUsd,
            settings.PerAgentAtLimit,
            settings.WarnAtPercent);

    public static CostBucketContract ToContract(CostBucketRow row) =>
        new(row.Key, row.Label, row.CostUsd, row.EstimatedUsd, row.Tokens, row.Sessions, row.CodexCredits);

    public static CostInsightContract ToContract(CostInsight insight, string? agentTitle) =>
        new(
            insight.Kind,
            insight.Severity,
            insight.SessionId,
            agentTitle,
            insight.Title,
            insight.Detail,
            insight.SavingsUsd,
            insight.Measured,
            CostInsightSettings.For(insight.Kind));

    public static OptimizationComparisonContract ToContract(OptimizationComparison comparison) =>
        new(
            comparison.AgentId.Value,
            comparison.Model,
            comparison.StandardSamples,
            comparison.StandardOutputTokens,
            comparison.ConciseSamples,
            comparison.ConciseOutputTokens,
            comparison.OptimizedSamples,
            comparison.OptimizedOutputTokens);

    public static CostYieldTotalsContract ToContract(CostYieldSummary yield) =>
        new(
            yield.Totals.GetValueOrDefault(LaneYieldContract.Productive),
            yield.Totals.GetValueOrDefault(LaneYieldContract.Reverted),
            yield.Totals.GetValueOrDefault(LaneYieldContract.Abandoned),
            yield.Totals.GetValueOrDefault(LaneYieldContract.Ambiguous));

    public static CostSummaryContract ToContract(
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
            titles[row.SessionId] = Title(row);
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
            Buckets(data.Days),
            Buckets(data.Repositories),
            [.. data.Lanes.Select(row => ToContract(row) with { Yield = LaneYield(row, laneYields) })],
            Buckets(data.Models),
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
            [.. insights.Select(insight => ToContract(insight, insight.SessionId is { } id ? titles.GetValueOrDefault(id) : null))],
            budgets,
            ToContract(budgetSettings),
            [.. optimizations.Select(ToContract)],
            ToContract(yield),
            range.Hourly ? Buckets(data.Hours) : [],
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
                        CostOutcomes.From(yield.Sessions.TryGetValue(row.SessionId, out var sessionYield) ? sessionYield : null),
                        row.DeletedAt is not null))
                    .OrderByDescending(row => row.CostUsd)
                    .ThenBy(row => row.AgentId)
            ],
            new CostPeriodTotalsContract(range.PreviousFrom, range.From, data.Previous.CostUsd, data.Previous.Tokens),
            CostOptimizations.RetryCostUsd(inputs),
            CostOptimizations.OneShotEditRate(inputs));
    }

    public static string Title(CostSessionRow row) => string.IsNullOrWhiteSpace(row.Title) ? CostReportLabels.UntitledAgent : row.Title;

    private static CostBucketContract[] Buckets(IReadOnlyList<CostBucketRow> rows)
    {
        var buckets = new CostBucketContract[rows.Count];
        for (var index = 0; index < rows.Count; index++)
        {
            buckets[index] = ToContract(rows[index]);
        }

        return buckets;
    }

    private static LaneYieldContract LaneYield(CostBucketRow row, IReadOnlyDictionary<Guid, LaneYieldContract> laneYields) =>
        Guid.TryParse(row.Key, out var laneId) ? laneYields.GetValueOrDefault(laneId, LaneYieldContract.Ambiguous) : LaneYieldContract.Ambiguous;
}
