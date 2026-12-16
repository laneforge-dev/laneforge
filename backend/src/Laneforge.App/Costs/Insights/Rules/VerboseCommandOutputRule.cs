using System.Globalization;
using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Costs;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Insights.Rules;

internal sealed class VerboseCommandOutputRule : ICostInsightRule
{
    public const string Kind = "verboseCommandOutput";
    public const int MinimumResults = 3;
    public const int AverageCharacters = 4096;
    public const int CompactCharacters = 1024;
    public const int CharactersPerToken = 4;

    public IEnumerable<CostInsight> Evaluate(CostInsightContext context)
    {
        foreach (var input in context.Sessions)
        {
            if (input.Session.CompactCommandOutput)
            {
                continue;
            }

            var lengths = CommandResultLengths(input);
            if (lengths.Count < MinimumResults || lengths.Average() <= AverageCharacters)
            {
                continue;
            }

            var excessTokens = lengths.Sum(length => Math.Max(0, length - CompactCharacters)) / (double)CharactersPerToken;
            yield return new CostInsight(
                Kind,
                CostInsightSeverityContract.Medium,
                input.Session.SessionId,
                "Command output is verbose",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{lengths.Count} command results averaged {lengths.Average() / 1024:0.#} KB. Compact command output keeps failures and trims successful runs."),
                new ErrorValues { { "count", lengths.Count }, { "averageKilobytes", Math.Round(lengths.Average() / 1024, 1) } },
                context.Pricing.EstimateStandardInput(input.MainModel, excessTokens),
                false);
        }
    }

    private static List<int> CommandResultLengths(CostSessionInput input)
    {
        HashSet<string> commands = new(StringComparer.Ordinal);
        List<int> lengths = [];
        foreach (var activity in input.Activity)
        {
            if (activity is { Kind: CostActivityKind.ToolStarted, ToolCategory: AgentToolCategory.Command, ToolUseId: { } id })
            {
                commands.Add(id);
            }
            else if (activity is { Kind: CostActivityKind.ToolFinished, ToolUseId: { } resultId } && commands.Remove(resultId))
            {
                lengths.Add(activity.ResultLength);
            }
        }

        return lengths;
    }
}
