using System.Globalization;
using Laneforge.App.Abstraction.Costs;
using Laneforge.App.Costs.Pricing;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Costs.Insights.Rules;

internal sealed class BigContextRule : ICostInsightRule
{
    public const long MinimumPromptPerCall = 150_000;
    public const double MinimumInputOutputRatio = 25;
    public const double NearlyFull = 0.8;

    public IEnumerable<CostInsight> Evaluate(CostInsightContext context)
    {
        foreach (var input in context.Sessions)
        {
            if (input.Usages.Count == 0)
            {
                continue;
            }

            var last = input.Usages[^1].Usage;
            if (input.Session.Status is AgentSessionStatusContract.Running or AgentSessionStatusContract.Idle or AgentSessionStatusContract.Starting or AgentSessionStatusContract.Resumable
                && last is { ContextTokens: { } tokens, ContextWindow: > 0 and var window }
                && (double)tokens / window >= NearlyFull
                && tokens <= window)
            {
                yield return new CostInsight(
                    "contextFull",
                    CostInsightSeverityContract.High,
                    input.Session.SessionId,
                    "Context nearly full",
                    string.Create(CultureInfo.InvariantCulture, $"{(double)tokens / window * 100:N0}% of the context window is used. Compact or start fresh before the next task."),
                    null,
                    true);
                continue;
            }

            var prompt = SessionActivity.Usages(input).Sum(ModelCost.PromptTokens);
            var output = Math.Max(1, SessionActivity.Usages(input).Sum(usage => usage.OutputTokens));
            var perCall = prompt / input.Usages.Count;
            var ratio = (double)prompt / output;
            if (perCall < MinimumPromptPerCall || ratio < MinimumInputOutputRatio)
            {
                continue;
            }

            yield return new CostInsight(
                "bigContext",
                perCall >= 300_000 ? CostInsightSeverityContract.Medium : CostInsightSeverityContract.Low,
                input.Session.SessionId,
                "Large context for small answers",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Each call sends about {perCall / 1000:N0}k tokens and gets {ratio:N0} times less back. Start fresh with only the goal, the files and the failing output."),
                null,
                true);
        }
    }
}
