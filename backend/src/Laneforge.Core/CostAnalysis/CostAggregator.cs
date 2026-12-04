using System.Globalization;
using Laneforge.Core.Abstraction.Pricing;
using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.CostAnalysis;

internal static class CostAggregator
{
    public const string NoKey = "none";
    public const string UnknownModel = "unknown";

    public static CostSummary Summarize(
        IReadOnlyList<CostSessionInput> sessions,
        TimeSpan utcOffset,
        IModelPricing pricing,
        CostLaneLookup? lanes = null)
    {
        lanes ??= new CostLaneLookup([]);
        var rows = sessions
            .SelectMany(input => input.Records.Select(record => (
                input.Session,
                Record: record,
                Credits: input.Session.Vendor == AgentVendor.Codex && record.Usage is { } usage
                    ? pricing.EstimateCredits(usage)
                    : null)))
            .ToArray();

        return new CostSummary(
            SumCredits(rows.Select(row => row.Credits)),
            rows.Sum(row => row.Record.CostUsd ?? 0),
            rows.Where(row => row.Record.Estimated).Sum(row => row.Record.CostUsd ?? 0),
            rows.Sum(row => Tokens(row.Record)),
            rows.Sum(row => row.Record.Usage?.CachedInputTokens ?? 0),
            rows.Where(row => row.Record.CostUsd is null).Sum(row => Tokens(row.Record)),
            [
                .. rows
                    .Where(row => row.Record is { CostUsd: null, Usage: not null })
                    .Select(row => row.Record.Usage!.Model ?? UnknownModel)
                    .Distinct(StringComparer.Ordinal)
                    .Order(StringComparer.Ordinal)
            ],
            [.. Group(rows, row => Hour(row.Record.OccurredAt, utcOffset)).OrderBy(bucket => bucket.Key, StringComparer.Ordinal)],
            [.. Group(rows, row => Day(row.Record.OccurredAt, utcOffset)).OrderBy(bucket => bucket.Key, StringComparer.Ordinal)],
            ByCost(Group(rows, row => Key(row.Record.RepositoryId ?? row.Session.RepositoryId))),
            ByCost(Group(rows, row => lanes.Resolve(row.Session, row.Record).Key)),
            ByCost(Group(rows, row => row.Record.Usage?.Model ?? UnknownModel)),
            ByCost(Group(rows, row => row.Session.Id.ToString())));
    }

    public static IReadOnlyList<OptimizationComparison> CompareOptimizations(
        IReadOnlyList<CostSessionInput> sessions,
        IModelPricing pricing) =>
    [
        .. sessions
            .Where(input => input.Session.Kind == AgentSessionKind.Managed)
            .SelectMany(input => input.Records.Where(record => record.Usage is not null)
                .Select(record => (input.Session, Usage: record.Usage!)))
            .GroupBy(row => (row.Session.Vendor, Model: pricing.Normalize(row.Usage.Model)))
            .Where(group => group.Key.Model is not null)
            .Select(group =>
            {
                var concise = group.Where(row => row.Session.ConciseResponses).Select(row => row.Usage.OutputTokens).ToArray();
                var optimized = group
                    .Where(row => row.Session is
                    {
                        ConciseResponses: true,
                        CompactCommandOutput: true
                    })
                    .Select(row => row.Usage.OutputTokens)
                    .ToArray();
                var standard = group
                    .Where(row => row.Session is
                    {
                        ConciseResponses: false,
                        CompactCommandOutput: false
                    })
                    .Select(row => row.Usage.OutputTokens)
                    .ToArray();
                return concise.Length == 0
                    ? null
                    : new OptimizationComparison(
                        group.Key.Vendor, group.Key.Model!, standard.Length,
                        standard.Length == 0 ? null : standard.Average(), concise.Length, concise.Average(),
                        optimized.Length, optimized.Length == 0 ? null : optimized.Average());
            })
            .OfType<OptimizationComparison>()
            .OrderBy(comparison => comparison.Vendor)
            .ThenBy(comparison => comparison.Model, StringComparer.Ordinal)
    ];

    public static string Day(DateTimeOffset occurredAt, TimeSpan utcOffset) =>
        occurredAt.ToOffset(utcOffset).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string Hour(DateTimeOffset occurredAt, TimeSpan utcOffset) =>
        occurredAt.ToOffset(utcOffset).ToString("yyyy-MM-dd'T'HH", CultureInfo.InvariantCulture);

    public static double RetryCostUsd(IReadOnlyList<CostSessionInput> sessions) =>
        sessions.SelectMany(input => input.Records).Where(record => record.Retry).Sum(record => record.CostUsd ?? 0);

    public static double? OneShotEditRate(IReadOnlyList<CostSessionInput> sessions)
    {
        var edited = 0;
        var oneShot = 0;
        foreach (var input in sessions)
        {
            Dictionary<string, int> turn = new(StringComparer.Ordinal);
            foreach (var agentEvent in input.Activity.Append(new AgentEvent(AgentEventKind.Prompt)))
            {
                if (agentEvent.Kind == AgentEventKind.Prompt)
                {
                    edited += turn.Count;
                    oneShot += turn.Values.Count(count => count == 1);
                    turn.Clear();
                }
                else if (agentEvent is { Kind: AgentEventKind.FileChange, FilePath: { } path })
                {
                    turn[path] = turn.GetValueOrDefault(path) + 1;
                }
            }
        }

        return edited == 0 ? null : (double)oneShot / edited;
    }

    public static long Tokens(CostRecord record) =>
        record.Usage is { } usage
            ? usage.InputTokens + usage.CachedInputTokens + usage.CacheWriteTokens + usage.OutputTokens
            : 0;

    private static string Key(Guid? id) => id?.ToString() ?? NoKey;

    private static IReadOnlyList<CostBucket> ByCost(IEnumerable<CostBucket> buckets) =>
        [.. buckets.OrderByDescending(bucket => bucket.CostUsd).ThenBy(bucket => bucket.Key, StringComparer.Ordinal)];

    private static double? SumCredits(IEnumerable<double?> estimates)
    {
        double? total = null;
        foreach (var estimate in estimates.OfType<double>())
        {
            total = (total ?? 0) + estimate;
        }

        return total;
    }

    private static IEnumerable<CostBucket> Group(
        IEnumerable<(AgentSession Session, CostRecord Record, double? Credits)> rows,
        Func<(AgentSession Session, CostRecord Record, double? Credits), string> key) =>
        rows
            .GroupBy(key, StringComparer.Ordinal)
            .Select(group => new CostBucket(
                group.Key,
                group.Sum(row => row.Record.CostUsd ?? 0),
                group.Where(row => row.Record.Estimated).Sum(row => row.Record.CostUsd ?? 0),
                group.Sum(row => Tokens(row.Record)),
                group.Select(row => row.Session.Id).Distinct().Count(),
                SumCredits(group.Select(row => row.Credits))));
}
