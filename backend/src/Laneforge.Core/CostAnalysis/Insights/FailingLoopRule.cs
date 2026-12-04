using System.Globalization;
using Laneforge.Core.Abstraction.CostAnalysis;
using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.CostAnalysis.Insights;

internal sealed class FailingLoopRule : ICostInsightRule
{
    public const int MinimumFailures = 3;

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
                run.Count >= 6 ? CostInsightSeverity.High : CostInsightSeverity.Medium,
                input.Session.Id,
                "Loops on a failing step",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The same {run.Tool} call failed {run.Count} times in a row. Stop it after two failed attempts and change the approach."),
                null,
                true);
        }
    }

    private static (string Tool, int Count)? LongestFailingRun(CostSessionInput input)
    {
        var calls = new Dictionary<string, string>(StringComparer.Ordinal);
        string? currentKey = null;
        string? currentTool = null;
        var current = 0;
        (string Tool, int Count)? best = null;

        foreach (var agentEvent in input.Activity)
        {
            if (agentEvent is { Kind: AgentEventKind.ToolUse, ToolUseId: { } id })
            {
                calls[id] = $"{agentEvent.ToolName}\n{agentEvent.ToolInput ?? agentEvent.Text}";
                continue;
            }

            if (agentEvent is not { Kind: AgentEventKind.ToolResult, ToolUseId: { } resultId }
                || !calls.TryGetValue(resultId, out var key))
            {
                continue;
            }

            if (!agentEvent.IsError)
            {
                currentKey = null;
                current = 0;
                continue;
            }

            if (key == currentKey)
            {
                current++;
            }
            else
            {
                currentKey = key;
                currentTool = key[..key.IndexOf('\n', StringComparison.Ordinal)];
                current = 1;
            }

            if (best is null || current > best.Value.Count)
            {
                best = (string.IsNullOrEmpty(currentTool) ? "tool" : currentTool, current);
            }
        }

        return best;
    }
}
