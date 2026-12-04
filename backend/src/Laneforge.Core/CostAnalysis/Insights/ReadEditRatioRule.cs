using System.Globalization;
using Laneforge.Core.Abstraction.CostAnalysis;
using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.CostAnalysis.Insights;

internal sealed class ReadEditRatioRule : ICostInsightRule
{
    public const int MinimumEdits = 10;
    public const double MinimumRatio = 4;

    public IEnumerable<CostInsight> Evaluate(CostInsightContext context)
    {
        foreach (var input in context.Sessions.Where(input => input.Session.Vendor == AgentVendor.ClaudeCode))
        {
            var edits = SessionActivity.EditCount(input);
            if (edits < MinimumEdits)
            {
                continue;
            }

            var reads = SessionActivity.ReadCount(input);
            var ratio = (double)reads / edits;
            if (ratio >= MinimumRatio)
            {
                continue;
            }

            yield return new CostInsight(
                "editsBeforeReading",
                ratio < 2 ? CostInsightSeverity.Medium : CostInsightSeverity.Low,
                input.Session.Id,
                "Edits more than it reads",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{reads} reads for {edits} edits. Ask it to read each file and grep for callers before editing, so it needs fewer retries."),
                null,
                false);
        }
    }
}
