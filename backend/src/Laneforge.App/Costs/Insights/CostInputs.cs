using Laneforge.Agents.Models.Events;
using Laneforge.App.Costs.Models;
using Laneforge.App.Costs.Persistence;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Costs.Insights;

internal static class CostInputs
{
    public static CostSessionInput Build(CostSessionRow session, IReadOnlyList<CostRecord> records, SessionCostActivity activity, DateTimeOffset from, DateTimeOffset to)
    {
        var usages = new List<CostUsage>(records.Count);
        var inRange = new List<CostActivity>(activity.Activity.Count);
        var modelTokens = new Dictionary<string, long>(StringComparer.Ordinal);
        var retrying = false;
        var cost = 0d;
        var estimated = 0d;
        var activityIndex = 0;
        var recordIndex = 0;
        while (activityIndex < activity.Activity.Count || recordIndex < records.Count)
        {
            if (recordIndex >= records.Count
                || (activityIndex < activity.Activity.Count && activity.Activity[activityIndex].Sequence < records[recordIndex].EventSequence))
            {
                var item = activity.Activity[activityIndex++];
                retrying = item.Kind switch
                {
                    CostActivityKind.ToolFinished => item.IsError,
                    CostActivityKind.Retry => true,
                    CostActivityKind.Prompt => false,
                    _ => retrying
                };
                if (item.CreatedAt >= from && item.CreatedAt < to)
                {
                    inRange.Add(item);
                }

                continue;
            }

            var record = records[recordIndex++];
            var isEstimated = record.Source == CostSourceContract.Estimated;
            usages.Add(new CostUsage(record.EventSequence, record.OccurredAt, ToUsage(record), record.CostUsd, isEstimated, retrying));
            cost += record.CostUsd ?? 0;
            if (isEstimated)
            {
                estimated += record.CostUsd ?? 0;
            }

            if (record.Model is { } model)
            {
                modelTokens[model] = modelTokens.GetValueOrDefault(model) + record.InputTokens + record.OutputTokens;
            }
        }

        return new CostSessionInput(session, usages, inRange, MainModel(modelTokens), cost, estimated);
    }

    public static AgentUsage ToUsage(CostRecord record) =>
        new(
            record.Model,
            record.InputTokens,
            record.CachedInputTokens,
            record.CacheWriteTokens,
            record.OutputTokens,
            record.ReasoningTokens,
            record.CacheWriteLongTokens,
            record.ContextTokens,
            record.ContextWindow,
            null,
            record.OccurredAt,
            null);

    private static string? MainModel(Dictionary<string, long> modelTokens)
    {
        string? best = null;
        var bestTokens = long.MinValue;
        foreach (var pair in modelTokens)
        {
            if (pair.Value > bestTokens || (pair.Value == bestTokens && string.CompareOrdinal(pair.Key, best) < 0))
            {
                best = pair.Key;
                bestTokens = pair.Value;
            }
        }

        return best;
    }
}
