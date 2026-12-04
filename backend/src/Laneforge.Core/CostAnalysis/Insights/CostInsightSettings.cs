using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.CostAnalysis.Insights;

internal static class CostInsightSettings
{
    public static CostInsightSetting? For(string kind) => kind switch
    {
        VerboseCommandOutputRule.Kind => CostInsightSetting.CompactCommandOutput,
        VerboseResponsesRule.Kind => CostInsightSetting.ConciseResponses,
        _ => null
    };
}
