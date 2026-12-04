using System.Globalization;
using Laneforge.Core.Abstraction.CostAnalysis;
using Laneforge.Core.Agents.Verification;
using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.CostAnalysis.Insights;

internal sealed class VerboseCommandOutputRule : ICostInsightRule
{
    public const string Kind = "verboseCommandOutput";
    public const int MinimumResults = 3;
    public const int AverageCharacters = 4096;
    public const int CompactCharacters = 1024;
    public const int CharactersPerToken = 4;

    public IEnumerable<CostInsight> Evaluate(CostInsightContext context)
    {
        foreach (var input in context.Sessions.Where(input => !input.Session.CompactCommandOutput))
        {
            var lengths = CommandResultLengths(input).ToArray();
            if (lengths.Length < MinimumResults || lengths.Average() <= AverageCharacters)
            {
                continue;
            }

            var excessTokens = lengths.Sum(length => Math.Max(0, length - CompactCharacters)) / (double)CharactersPerToken;
            yield return new CostInsight(
                Kind,
                CostInsightSeverity.Medium,
                input.Session.Id,
                "Command output is verbose",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{lengths.Length} command results averaged {lengths.Average() / 1024:0.#} KB. Compact command output keeps failures and trims successful runs."),
                context.Pricing.EstimateStandardInput(SessionActivity.MainModel(input), excessTokens),
                false);
        }
    }

    private static IEnumerable<int> CommandResultLengths(CostSessionInput input)
    {
        HashSet<string> commands = new(StringComparer.Ordinal);
        foreach (var agentEvent in input.Activity)
        {
            if (agentEvent is { Kind: AgentEventKind.ToolUse, ToolUseId: { } id } && VerificationCommands.CommandOf(agentEvent) is not null)
            {
                commands.Add(id);
            }
            else if (agentEvent is { Kind: AgentEventKind.ToolResult, ToolUseId: { } resultId } && commands.Remove(resultId))
            {
                yield return agentEvent.Text?.Length ?? 0;
            }
        }
    }
}
