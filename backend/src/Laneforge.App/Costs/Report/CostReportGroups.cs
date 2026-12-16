using Laneforge.App.Costs.Persistence;

namespace Laneforge.App.Costs.Report;

internal static class CostReportGroups
{
    private const int DayLength = 10;

    public static CostTotalsRow Totals(IReadOnlyList<CostGroupRow> groups)
    {
        var totals = new CostTotalsRow();
        foreach (var group in groups)
        {
            totals.CostUsd += group.CostUsd;
            totals.EstimatedUsd += group.EstimatedUsd;
            totals.Tokens += group.Tokens;
            totals.CachedInputTokens += group.CachedInputTokens;
            totals.UnpricedTokens += group.UnpricedTokens;
        }

        return totals;
    }

    public static IReadOnlyList<string> UnpricedModels(IReadOnlyList<CostGroupRow> groups)
    {
        var models = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var group in groups)
        {
            if (group.HasUnpriced && group.Model is { } model)
            {
                models.Add(model);
            }
        }

        return [.. models];
    }

    public static IReadOnlyList<CostBucketRow> Days(IReadOnlyList<CostGroupRow> groups) =>
        ByKeyAscending(groups, static group => group.Bucket.Length > DayLength ? group.Bucket[..DayLength] : group.Bucket);

    public static IReadOnlyList<CostBucketRow> Hours(IReadOnlyList<CostGroupRow> groups) =>
        ByKeyAscending(groups, static group => group.Bucket);

    public static IReadOnlyList<CostBucketRow> Repositories(IReadOnlyList<CostGroupRow> groups, IReadOnlyDictionary<string, CostRepositoryRow> repositories)
    {
        var buckets = Aggregate(groups, static group => group.RepositoryId);
        var rows = new List<CostBucketRow>(buckets.Count);
        foreach (var (key, bucket) in buckets)
        {
            if (repositories.TryGetValue(key, out var repository))
            {
                var row = bucket.ToRow(key, repository.Name);
                row.Removed = repository.Removed;
                rows.Add(row);
            }
        }

        return ByCostDescending(rows);
    }

    public static IReadOnlyList<CostBucketRow> Lanes(IReadOnlyList<CostGroupRow> groups, IReadOnlyDictionary<string, string> laneNames)
    {
        var buckets = Aggregate(groups, static group => group.LaneId);
        var rows = new List<CostBucketRow>(buckets.Count);
        foreach (var (key, bucket) in buckets)
        {
            if (laneNames.TryGetValue(key, out var name))
            {
                rows.Add(bucket.ToRow(key, name));
            }
        }

        return ByCostDescending(rows);
    }

    public static IReadOnlyList<CostModelRow> Models(IReadOnlyList<CostGroupRow> groups)
    {
        var models = new Dictionary<string, (CostBucket Bucket, CostModelRow Row)>(StringComparer.Ordinal);
        foreach (var group in groups)
        {
            var key = group.Model ?? CostReportLabels.UnknownModel;
            if (!models.TryGetValue(key, out var entry))
            {
                entry = (new CostBucket(), new CostModelRow { Model = key });
                models[key] = entry;
            }

            entry.Bucket.Add(group);
            entry.Row.InputTokens += group.InputTokens;
            entry.Row.CachedInputTokens += group.CachedInputTokens;
            entry.Row.OutputTokens += group.OutputTokens;
        }

        var rows = new List<CostModelRow>(models.Count);
        foreach (var (bucket, row) in models.Values)
        {
            row.CostUsd = bucket.CostUsd;
            row.EstimatedUsd = bucket.EstimatedUsd;
            row.Tokens = bucket.Tokens;
            row.Sessions = bucket.Sessions.Count;
            rows.Add(row);
        }

        rows.Sort(static (left, right) => right.CostUsd.CompareTo(left.CostUsd) is var order and not 0 ? order : string.CompareOrdinal(left.Model, right.Model));
        return rows;
    }

    public static IReadOnlyList<CostSessionRow> Sessions(IReadOnlyList<CostGroupRow> groups, IReadOnlyDictionary<string, CostSessionRow> sessions)
    {
        var buckets = Aggregate(groups, static group => group.SessionId);
        var rows = new List<(string Key, CostSessionRow Row)>(buckets.Count);
        foreach (var (key, bucket) in buckets)
        {
            if (sessions.TryGetValue(key, out var session))
            {
                session.CostUsd = bucket.CostUsd;
                session.EstimatedUsd = bucket.EstimatedUsd;
                session.Tokens = bucket.Tokens;
                rows.Add((key, session));
            }
        }

        rows.Sort(static (left, right) => right.Row.CostUsd.CompareTo(left.Row.CostUsd) is var order and not 0 ? order : string.CompareOrdinal(left.Key, right.Key));
        var result = new CostSessionRow[rows.Count];
        for (var index = 0; index < rows.Count; index++)
        {
            result[index] = rows[index].Row;
        }

        return result;
    }

    public static string[] Distinct(IReadOnlyList<CostGroupRow> groups, Func<CostGroupRow, string> key)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var group in groups)
        {
            keys.Add(key(group));
        }

        return [.. keys];
    }

    private static IReadOnlyList<CostBucketRow> ByKeyAscending(IReadOnlyList<CostGroupRow> groups, Func<CostGroupRow, string> key)
    {
        var buckets = Aggregate(groups, key);
        var rows = new List<CostBucketRow>(buckets.Count);
        foreach (var (bucketKey, bucket) in buckets)
        {
            rows.Add(bucket.ToRow(bucketKey, bucketKey));
        }

        rows.Sort(static (left, right) => string.CompareOrdinal(left.Key, right.Key));
        return rows;
    }

    private static List<CostBucketRow> ByCostDescending(List<CostBucketRow> rows)
    {
        rows.Sort(static (left, right) => right.CostUsd.CompareTo(left.CostUsd) is var order and not 0 ? order : string.CompareOrdinal(left.Key, right.Key));
        return rows;
    }

    private static Dictionary<string, CostBucket> Aggregate(IReadOnlyList<CostGroupRow> groups, Func<CostGroupRow, string> key)
    {
        var buckets = new Dictionary<string, CostBucket>(StringComparer.Ordinal);
        foreach (var group in groups)
        {
            var bucketKey = key(group);
            if (!buckets.TryGetValue(bucketKey, out var bucket))
            {
                bucket = new CostBucket();
                buckets[bucketKey] = bucket;
            }

            bucket.Add(group);
        }

        return buckets;
    }
}
