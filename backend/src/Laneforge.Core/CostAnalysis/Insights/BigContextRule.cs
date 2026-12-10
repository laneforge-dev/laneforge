using System.Globalization;
using Laneforge.Core.Abstraction.CostAnalysis;
using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.CostAnalysis.Insights;

internal sealed class BigContextRule : ICostInsightRule
{
    public const long MinimumPromptPerCall = 150_000;
    public const double MinimumInputOutputRatio = 25;
    public const double NearlyFull = 0.8;

    private static readonly AgentSessionStatus[] ActiveStatuses = [AgentSessionStatus.Running, AgentSessionStatus.Idle, AgentSessionStatus.Starting, AgentSessionStatus.Resumable];

    public IEnumerable<CostInsight> Evaluate(CostInsightContext context)
    {
        foreach (var input in context.Sessions)
        {
            var usages = SessionActivity.Usages(input).ToArray();
            if (usages.Length == 0)
            {
                continue;
            }

            var last = usages[^1];
            if (ActiveStatuses.Contains(input.Session.Status)
                && last is { ContextTokens: { } tokens, ContextWindow: > 0 and var window }
                && (double)tokens / window >= NearlyFull
                && tokens <= window)
            {
                yield return new CostInsight(
                    "contextFull",
                    CostInsightSeverity.High,
                    input.Session.Id,
                    "Context nearly full",
                    string.Create(CultureInfo.InvariantCulture, $"{(double)tokens / window * 100:N0}% of the context window is used. Compact or start fresh before the next task."),
                    null,
                    true);
                continue;
            }

            var prompt = usages.Sum(context.Pricing.PromptTokens);
            var output = Math.Max(1, usages.Sum(usage => usage.OutputTokens));
            var perCall = prompt / usages.Length;
            var ratio = (double)prompt / output;
            if (perCall < MinimumPromptPerCall || ratio < MinimumInputOutputRatio)
            {
                continue;
            }

            yield return new CostInsight(
                "bigContext",
                perCall >= 300_000 ? CostInsightSeverity.Medium : CostInsightSeverity.Low,
                input.Session.Id,
                "Large context for small answers",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Each call sends about {perCall / 1000:N0}k tokens and gets {ratio:N0} times less back. Start fresh with only the goal, the files and the failing output."),
                null,
                true);
        }
    }
}
