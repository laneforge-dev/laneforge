using Laneforge.Agents.Claude.Protocol.Stream;
using Laneforge.Agents.Claude.Sessions;

namespace Laneforge.Agents.Claude.Parsing;

internal static class ClaudeTurnModel
{
    public const double CostTolerance = 1e-9;

    public static string? Of(ClaudeResultMessage result, ClaudeSessionState state, double? turnCost)
    {
        var previousCosts = state.PreviousModelCosts;
        if (result.ModelUsage is not { Count: > 0 } totals)
        {
            return state.Model;
        }

        state.PreviousModelCosts = totals.ToDictionary(entry => entry.Key, entry => entry.Value.CostUsd ?? 0);
        if (result.ModelUsageSinceLastResult is { Count: > 0 } usage
            && usage.Values.Sum(entry => entry.CostUsd ?? 0) <= turnCost + CostTolerance)
        {
            return usage.MaxBy(entry => entry.Value.CostUsd ?? 0).Key;
        }

        if (previousCosts is null)
        {
            return state.Model;
        }

        var highest = state.PreviousModelCosts.MaxBy(entry => entry.Value - previousCosts.GetValueOrDefault(entry.Key));
        return highest.Value - previousCosts.GetValueOrDefault(highest.Key) > CostTolerance ? highest.Key : state.Model;
    }
}
