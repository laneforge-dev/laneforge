using Laneforge.App.Costs.Insights.Rules;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Insights;

internal static class CostInsightSettings
{
    public static CostInsightSettingContract? For(string kind) => kind switch
    {
        VerboseCommandOutputRule.Kind => CostInsightSettingContract.CompactCommandOutput,
        VerboseResponsesRule.Kind => CostInsightSettingContract.ConciseResponses,
        _ => null
    };
}
