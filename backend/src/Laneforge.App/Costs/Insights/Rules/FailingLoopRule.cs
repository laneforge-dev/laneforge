using System.Globalization;
using Laneforge.App.Abstraction.Costs;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Insights.Rules;

internal sealed class FailingLoopRule : ICostInsightRule
{
    public const int MinimumFailures = 3;
    public const string FallbackTool = "tool";

    public IEnumerable<CostInsight> Evaluate(CostInsightContext context)
    {
        foreach (var input in context.Sessions)
        {
            if (LongestFailingRun(input) is not { Count: >= MinimumFailures } run)
            {
                continue;
            }

            yield return new CostInsight(
                "failingLoop",
                run.Count >= 6 ? CostInsightSeverityContract.High : CostInsightSeverityContract.Medium,
                input.Session.SessionId,
                "Loops on a failing step",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The same {run.Tool} call failed {run.Count} times in a row. Stop it after two failed attempts and change the approach."),
                new ErrorValues { { "tool", run.Tool == FallbackTool ? null : run.Tool }, { "count", run.Count } },
                null,
                true);
        }
    }

    private static FailingRun? LongestFailingRun(CostSessionInput input)
    {
        var calls = new Dictionary<string, CostActivity>(StringComparer.Ordinal);
        CostActivity? currentCall = null;
        var current = 0;
        FailingRun? best = null;

        foreach (var activity in input.Activity)
        {
            if (activity is { Kind: CostActivityKind.ToolStarted, ToolUseId: { } id })
            {
                calls[id] = activity;
                continue;
            }

            if (activity is not { Kind: CostActivityKind.ToolFinished, ToolUseId: { } resultId }
                || !calls.TryGetValue(resultId, out var call))
            {
                continue;
            }

            if (!activity.IsError)
            {
                currentCall = null;
                current = 0;
                continue;
            }

            if (currentCall is not null && SameCall(currentCall, call))
            {
                current++;
            }
            else
            {
                currentCall = call;
                current = 1;
            }

            if (best is null || current > best.Value.Count)
            {
                best = new FailingRun(string.IsNullOrEmpty(call.ToolName) ? FallbackTool : call.ToolName, current);
            }
        }

        return best;
    }

    private static bool SameCall(CostActivity first, CostActivity second) =>
        string.Equals(first.ToolName, second.ToolName, StringComparison.Ordinal)
        && string.Equals(first.ToolInput, second.ToolInput, StringComparison.Ordinal);
}
