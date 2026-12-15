using Laneforge.App.Abstraction.Costs;
using Laneforge.App.Costs.Insights;
using Laneforge.App.Costs.Insights.Rules;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Costs.Report;

internal static class CostOptimizations
{
    public static IReadOnlyList<OptimizationComparison> Compare(IReadOnlyList<CostSessionInput> sessions, IModelPricing pricing)
    {
        var groups = new Dictionary<ModelOutputKey, OptimizationGroup>();
        foreach (var input in sessions)
        {
            if (input.Session.Kind != AgentSessionKindContract.Managed)
            {
                continue;
            }

            foreach (var usage in input.Usages)
            {
                if (pricing.Normalize(usage.Usage.Model) is not { } model)
                {
                    continue;
                }

                var key = new ModelOutputKey(input.Session.AgentId, model);
                if (!groups.TryGetValue(key, out var group))
                {
                    group = new OptimizationGroup();
                    groups[key] = group;
                }

                var output = usage.Usage.OutputTokens;
                if (input.Session.ConciseResponses)
                {
                    group.Concise.Add(output);
                    if (input.Session.CompactCommandOutput)
                    {
                        group.Optimized.Add(output);
                    }
                }
                else if (!input.Session.CompactCommandOutput)
                {
                    group.Standard.Add(output);
                }
            }
        }

        return
        [
            .. groups
                .Where(pair => pair.Value.Concise.Count > 0)
                .Select(pair => new OptimizationComparison(
                    pair.Key.AgentId,
                    pair.Key.Model,
                    pair.Value.Standard.Count,
                    pair.Value.Standard.Count == 0 ? null : pair.Value.Standard.Average(),
                    pair.Value.Concise.Count,
                    pair.Value.Concise.Average(),
                    pair.Value.Optimized.Count,
                    pair.Value.Optimized.Count == 0 ? null : pair.Value.Optimized.Average()))
                .OrderBy(comparison => comparison.AgentId.Value, StringComparer.Ordinal)
                .ThenBy(comparison => comparison.Model, StringComparer.Ordinal)
        ];
    }

    public static double RetryCostUsd(IReadOnlyList<CostSessionInput> sessions)
    {
        var total = 0d;
        foreach (var input in sessions)
        {
            foreach (var usage in input.Usages)
            {
                if (usage.Retry)
                {
                    total += usage.CostUsd ?? 0;
                }
            }
        }

        return total;
    }

    public static double? OneShotEditRate(IReadOnlyList<CostSessionInput> sessions)
    {
        var edited = 0;
        var oneShot = 0;
        var turn = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var input in sessions)
        {
            turn.Clear();
            foreach (var activity in input.Activity)
            {
                if (activity.Kind == CostActivityKind.Prompt)
                {
                    Close(turn, ref edited, ref oneShot);
                }
                else if (activity is { Kind: CostActivityKind.FileChanged, FilePath: { } path })
                {
                    turn[path] = turn.GetValueOrDefault(path) + 1;
                }
            }

            Close(turn, ref edited, ref oneShot);
        }

        return edited == 0 ? null : (double)oneShot / edited;
    }

    private static void Close(Dictionary<string, int> turn, ref int edited, ref int oneShot)
    {
        edited += turn.Count;
        foreach (var count in turn.Values)
        {
            if (count == 1)
            {
                oneShot++;
            }
        }

        turn.Clear();
    }
}
