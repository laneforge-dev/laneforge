using Laneforge.Contracts.Features.Costs.Models;
using Laneforge.Core.Abstraction.Pricing;
using Laneforge.Core.CostAnalysis;
using Laneforge.Core.CostAnalysis.Budgets;
using Laneforge.Core.CostAnalysis.Insights;
using Laneforge.Core.CostAnalysis.Models;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Costs.Extensions;
using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.Settings.Services;

namespace Laneforge.Host.Features.Costs.Services;

[ScopedService]
internal sealed class CostReportService(
    ILaneforgeDatabase database,
    CostEventReader eventReader,
    LaneYieldService laneYield,
    ConflictRadarService radarService,
    CostAnalyzer analyzer,
    IModelPricing pricing,
    BudgetSettingsService budgets,
    SettingsService agentSettings,
    TimeProvider timeProvider)
{
    public const string NoRepositoryLabel = "No repository";
    public const string UntitledAgent = "Untitled agent";

    private static readonly string[] Kinds =
    [
        CostEventReader.UsageKind,
        AgentEventKindText.ToText(AgentEventKind.ToolUse),
        AgentEventKindText.ToText(AgentEventKind.ToolResult),
        AgentEventKindText.ToText(AgentEventKind.FileChange),
        AgentEventKindText.ToText(AgentEventKind.Prompt),
        AgentEventKindText.ToText(AgentEventKind.Retry)
    ];

    public static readonly TimeSpan HourlyRange = TimeSpan.FromDays(1);

    public async Task<CostSummaryContract> BuildAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        TimeSpan utcOffset,
        Guid? repositoryId,
        AgentVendorContract? vendor,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var settings = budgets.Current;
        var budgetStart = BudgetCalculator.EarliestPeriodStart(settings, now, utcOffset);
        var previousFrom = from - (to - from);
        var loadFrom = budgetStart is { } start && start < previousFrom ? start : previousFrom;

        var deletedSessions = await eventReader.ListDeletedSessionsAsync(cancellationToken);
        var deletedIds = deletedSessions.Select(session => session.Id).ToHashSet();
        List<AgentSession> sessions =
        [
            .. await database.AgentSessions.ListVisibleAsync(cancellationToken),
            .. deletedSessions
        ];
        var events = await eventReader.ReadAsync(Kinds, loadFrom, cancellationToken);

        var vendorFilter = vendor?.ToVendor();
        AgentSession[] scoped =
        [
            .. sessions.Where(session =>
                (repositoryId is null || session.RepositoryId == repositoryId)
                && (vendorFilter is null || session.Vendor == vendorFilter))
        ];
        var inputs = CostAnalyzer.BuildInputs(scoped, events, from, to);
        var previousInputs = CostAnalyzer.BuildInputs(scoped, events, previousFrom, from);
        var laneLookup = await ReadLanesAsync(inputs, cancellationToken);
        var costLanes = inputs
            .SelectMany(input => input.Records.Select(record => laneLookup.Resolve(input.Session, record)))
            .DistinctBy(lane => lane.Key, StringComparer.Ordinal)
            .ToDictionary(lane => lane.Key, StringComparer.Ordinal);
        var summary = CostAggregator.Summarize(inputs, utcOffset, pricing, laneLookup);
        var insights = analyzer.FindInsights(inputs, Overlaps(inputs), await EnabledSettingsAsync(cancellationToken));
        var statuses = BudgetReportService.Evaluate(settings, events, budgetStart, now, utcOffset);

        var repositories = await database.Repositories.OrderByName().ToListAsync(cancellationToken);
        var repositoryLabels = repositories.ToDictionary(repository => repository.Id.ToString(), repository => repository.Name, StringComparer.Ordinal);
        var laneResults = await laneYield.ReadAsync(repositories, costLanes.Values, cancellationToken);
        var yield = CostYieldAggregator.Summarize(inputs, laneLookup, laneResults);
        var titles = sessions.ToDictionary(session => session.Id.ToString(), session => session.Title ?? UntitledAgent);

        return new CostSummaryContract(
            from,
            to,
            summary.CodexCredits,
            summary.TotalUsd,
            summary.EstimatedUsd,
            summary.Tokens,
            summary.CachedInputTokens,
            summary.UnpricedTokens,
            summary.UnpricedModels,
            pricing.PricesAsOf,
            [.. summary.Days.Select(bucket => bucket.ToContract(bucket.Key))],
            [.. summary.Repositories.Select(bucket => bucket.ToContract(repositoryLabels.GetValueOrDefault(bucket.Key, NoRepositoryLabel)))],
            [.. summary.Lanes.Select(bucket => bucket.ToContract(costLanes[bucket.Key].Label) with
            {
                Yield = laneResults.GetValueOrDefault(bucket.Key, CostYieldKind.Ambiguous).ToContract()
            })],
            [.. summary.Models.Select(bucket => bucket.ToContract(bucket.Key))],
            [.. summary.Sessions.Select(bucket => bucket.ToContract(titles.GetValueOrDefault(bucket.Key, UntitledAgent)) with
            {
                Yield = yield.Sessions.GetValueOrDefault(Guid.Parse(bucket.Key), CostYieldKind.Ambiguous).ToContract()
            })],
            [.. insights.Select(insight => insight.ToContract(insight.SessionId is { } sessionId ? titles.GetValueOrDefault(sessionId.ToString()) : null))],
            statuses,
            settings.ToContract(),
            [.. CostAggregator.CompareOptimizations(inputs, pricing).Select(comparison => new OptimizationComparisonContract(
                comparison.Vendor.ToContract(),
                comparison.Model,
                comparison.StandardSamples,
                comparison.StandardOutputTokens,
                comparison.ConciseSamples,
                comparison.ConciseOutputTokens,
                comparison.OptimizedSamples,
                comparison.OptimizedOutputTokens))],
            yield.ToContract(),
            to - from <= HourlyRange ? [.. summary.Hours.Select(bucket => bucket.ToContract(bucket.Key))] : [],
            [
                .. inputs
                    .Where(input => input.CostUsd > 0 || input.Records.Count > 0)
                    .Select(input => new CostSessionContract(
                        input.Session.Id,
                        input.Session.Title ?? UntitledAgent,
                        input.Session.RepositoryId,
                        input.Session.Vendor.ToContract(),
                        SessionActivity.MainModel(input),
                        input.Records.Sum(CostAggregator.Tokens),
                        input.CostUsd,
                        (yield.Sessions.TryGetValue(input.Session.Id, out var sessionYield) ? sessionYield : (CostYieldKind?)null).ToOutcome(),
                        deletedIds.Contains(input.Session.Id)))
                    .OrderByDescending(row => row.CostUsd)
                    .ThenBy(row => row.AgentId)
            ],
            new CostPeriodTotalsContract(
                previousFrom,
                from,
                previousInputs.Sum(input => input.CostUsd),
                previousInputs.SelectMany(input => input.Records).Sum(CostAggregator.Tokens)),
            CostAggregator.RetryCostUsd(inputs),
            CostAggregator.OneShotEditRate(inputs));
    }

    private async Task<HashSet<CostInsightSetting>> EnabledSettingsAsync(CancellationToken cancellationToken)
    {
        var current = await agentSettings.GetAsync(cancellationToken);
        HashSet<CostInsightSetting> enabled = [];
        if (current.ConciseResponses)
        {
            enabled.Add(CostInsightSetting.ConciseResponses);
        }

        if (current.CompactCommandOutput)
        {
            enabled.Add(CostInsightSetting.CompactCommandOutput);
        }

        return enabled;
    }

    private List<CostLaneOverlap> Overlaps(IReadOnlyList<CostSessionInput> inputs)
    {
        List<CostLaneOverlap> overlaps = [];
        foreach (var repositoryId in inputs.Select(input => input.Session.RepositoryId).OfType<Guid>().Distinct())
        {
            if (radarService.FindCachedSnapshot(repositoryId) is not { } snapshot)
            {
                continue;
            }

            var lanes = snapshot.Lanes.ToDictionary(lane => lane.Id, StringComparer.Ordinal);
            var groups = snapshot.Overlaps
                .GroupBy(overlap => string.Join('\n', overlap.Lanes.Select(lane => lane.LaneId).Order(StringComparer.Ordinal)), StringComparer.Ordinal);
            foreach (var group in groups)
            {
                var laneIds = group.First().Lanes.Select(lane => lane.LaneId).Distinct(StringComparer.Ordinal).ToArray();
                var paths = laneIds
                    .Select(laneId => lanes.TryGetValue(laneId, out var lane) ? lane.WorktreePath : null)
                    .OfType<string>()
                    .ToArray();
                overlaps.Add(new CostLaneOverlap(
                    repositoryId,
                    [.. group.First().Lanes.Select(lane => lane.LaneName).Distinct(StringComparer.Ordinal)],
                    paths,
                    group.Count()));
            }
        }

        return overlaps;
    }

    private async Task<CostLaneLookup> ReadLanesAsync(
        IReadOnlyList<CostSessionInput> inputs,
        CancellationToken cancellationToken)
    {
        List<StoredLane> lanes = [];
        var repositories = inputs.SelectMany(input => input.Records.Select(record => record.RepositoryId))
            .OfType<Guid>()
            .Distinct();
        foreach (var repositoryId in repositories)
        {
            lanes.AddRange(await database.Lanes.ForRepository(repositoryId).ToListAsync(cancellationToken));
        }

        return new CostLaneLookup(lanes);
    }
}
