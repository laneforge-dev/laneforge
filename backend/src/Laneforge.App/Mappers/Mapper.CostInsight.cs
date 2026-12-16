using Laneforge.App.Costs.Insights;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static CostInsightContract Map(CostInsight insight, string? agentTitle) =>
        new(
            insight.Kind,
            insight.Severity,
            insight.SessionId,
            agentTitle,
            insight.Title,
            insight.Detail,
            insight.Values,
            insight.SavingsUsd,
            insight.Measured,
            CostInsightSettings.For(insight.Kind));
}
