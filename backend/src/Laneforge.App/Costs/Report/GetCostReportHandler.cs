using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Costs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Costs.Budgets.Models;
using Laneforge.App.Costs.Insights;
using Laneforge.App.Costs.Models;
using Laneforge.App.Costs.Persistence;
using Laneforge.App.Costs.Yield;
using Laneforge.App.Mappers;
using Laneforge.App.Persistence;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Costs.Models;
using Mediator;

namespace Laneforge.App.Costs.Report;

internal sealed class GetCostReportHandler(
    CostReportReader reports,
    ILaneforgeStore store,
    CostActivityReader activity,
    LaneYieldReader yields,
    CostAnalyzer analyzer,
    CostLaneOverlaps overlaps,
    IBudgetGuard budgets,
    ISettings<BudgetSettings> budgetSettings,
    ISettings<GeneralSettings> general,
    IModelPricing pricing,
    TimeProvider timeProvider) : IQueryHandler<GetCostReportQuery, CostSummaryContract>
{
    public async ValueTask<CostSummaryContract> Handle(GetCostReportQuery query, CancellationToken cancellationToken)
    {
        var range = CostReportRange.Create(query.From, query.To, query.TimeZoneOffsetMinutes, timeProvider.GetUtcNow());
        var data = await reports.ReadAsync(range, query.RepositoryId, query.Agent is { } agent ? new AgentId(agent) : null, cancellationToken);
        var inputs = await BuildInputsAsync(data, range, cancellationToken);
        var laneYields = await yields.ReadAsync(data.CostLanes, cancellationToken);
        var yield = CostYieldAggregator.Summarize(inputs, laneYields);
        var insights = analyzer.FindInsights(inputs, overlaps.For(RepositoryIds(data)), EnabledSettings(general.Current));
        return Mapper.Map(
            data,
            inputs,
            laneYields,
            yield,
            insights,
            budgets.Current(range.UtcOffset),
            budgetSettings.Current,
            CostOptimizations.Compare(inputs, pricing),
            pricing.PricesAsOf,
            range);
    }

    private async Task<IReadOnlyList<CostSessionInput>> BuildInputsAsync(CostReportData data, CostReportRange range, CancellationToken cancellationToken)
    {
        if (data.Sessions.Count == 0)
        {
            return [];
        }

        var sessionIds = new Guid[data.Sessions.Count];
        for (var index = 0; index < sessionIds.Length; index++)
        {
            sessionIds[index] = data.Sessions[index].SessionId;
        }

        var records = await store.CostRecords.ForSessions(sessionIds, range.From, range.To)
            .OrderBy(record => record.SessionId)
            .ThenBy(record => record.EventSequence)
            .ToListAsync(cancellationToken);
        var bySession = new Dictionary<Guid, List<CostRecord>>(sessionIds.Length);
        foreach (var record in records)
        {
            if (!bySession.TryGetValue(record.SessionId, out var list))
            {
                list = [];
                bySession[record.SessionId] = list;
            }

            list.Add(record);
        }

        var inputs = new CostSessionInput[data.Sessions.Count];
        for (var index = 0; index < inputs.Length; index++)
        {
            var row = data.Sessions[index];
            var sessionActivity = await activity.ReadAsync(new SessionActivityKey(row.SessionId, row.LastSequence), cancellationToken);
            inputs[index] = CostInputs.Build(row, bySession.TryGetValue(row.SessionId, out var list) ? list : [], sessionActivity, range.From, range.To);
        }

        return inputs;
    }

    private static HashSet<Guid> RepositoryIds(CostReportData data)
    {
        var ids = new HashSet<Guid>();
        foreach (var row in data.Sessions)
        {
            ids.Add(row.RepositoryId);
        }

        return ids;
    }

    private static HashSet<CostInsightSettingContract> EnabledSettings(GeneralSettings settings)
    {
        HashSet<CostInsightSettingContract> enabled = [];
        if (settings.ConciseResponses)
        {
            enabled.Add(CostInsightSettingContract.ConciseResponses);
        }

        if (settings.CompactCommandOutput)
        {
            enabled.Add(CostInsightSettingContract.CompactCommandOutput);
        }

        return enabled;
    }
}
