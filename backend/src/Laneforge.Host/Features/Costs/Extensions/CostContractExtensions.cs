using Laneforge.Core.CostAnalysis.Insights;
using Laneforge.Contracts.Features.Costs.Models;
using Laneforge.Core.CostAnalysis.Budgets;
using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Host.Features.Costs.Extensions;

internal static class CostContractExtensions
{
    extension(CostBucket bucket)
    {
        internal CostBucketContract ToContract(string label) =>
            new(bucket.Key, label, bucket.CostUsd, bucket.EstimatedUsd, bucket.Tokens, bucket.Sessions, bucket.CodexCredits);
    }

    extension(CostYieldKind yield)
    {
        internal LaneYieldContract ToContract() => yield switch
        {
            CostYieldKind.Productive => LaneYieldContract.Productive,
            CostYieldKind.Reverted => LaneYieldContract.Reverted,
            CostYieldKind.Abandoned => LaneYieldContract.Abandoned,
            CostYieldKind.Mixed => LaneYieldContract.Mixed,
            _ => LaneYieldContract.Ambiguous
        };
    }

    extension(CostYieldSummary yield)
    {
        internal CostYieldTotalsContract ToContract() =>
            new(
                yield.Totals.GetValueOrDefault(CostYieldKind.Productive),
                yield.Totals.GetValueOrDefault(CostYieldKind.Reverted),
                yield.Totals.GetValueOrDefault(CostYieldKind.Abandoned),
                yield.Totals.GetValueOrDefault(CostYieldKind.Ambiguous));
    }

    extension(CostInsight insight)
    {
        internal CostInsightContract ToContract(string? agentTitle) =>
            new(
                insight.Kind,
                insight.Severity switch
                {
                    CostInsightSeverity.High => CostInsightSeverityContract.High,
                    CostInsightSeverity.Medium => CostInsightSeverityContract.Medium,
                    _ => CostInsightSeverityContract.Low
                },
                insight.SessionId,
                agentTitle,
                insight.Title,
                insight.Detail,
                insight.SavingsUsd,
                insight.Measured,
                CostInsightSettings.For(insight.Kind)?.ToContract());
    }

    extension(BudgetStatus status)
    {
        internal BudgetStatusContract ToContract() =>
            new(
                status.Period switch
                {
                    BudgetPeriod.Day => BudgetPeriodContract.Day,
                    BudgetPeriod.Week => BudgetPeriodContract.Week,
                    _ => BudgetPeriodContract.Month
                },
                status.LimitUsd,
                status.SpentUsd,
                status.ProjectedUsd,
                status.State switch
                {
                    BudgetState.Over => BudgetStateContract.Over,
                    BudgetState.Warn => BudgetStateContract.Warn,
                    _ => BudgetStateContract.Under
                },
                status.PeriodStart,
                status.PeriodEnd);
    }

    extension(BudgetSettings settings)
    {
        internal BudgetSettingsContract ToContract() =>
            new(
                settings.DailyUsd,
                settings.WeeklyUsd,
                settings.MonthlyUsd,
                settings.PerAgentUsd,
                settings.WarnAtPercent,
                settings.AtLimit == BudgetLimitAction.BlockNewAgents
                    ? BudgetLimitActionContract.BlockNewAgents
                    : BudgetLimitActionContract.WarnOnly);
    }

    extension(CostInsightSetting setting)
    {
        internal CostInsightSettingContract ToContract() => setting switch
        {
            CostInsightSetting.ConciseResponses => CostInsightSettingContract.ConciseResponses,
            _ => CostInsightSettingContract.CompactCommandOutput
        };
    }

    extension(CostYieldKind? yield)
    {
        internal CostSessionOutcomeContract ToOutcome() => yield switch
        {
            CostYieldKind.Productive => CostSessionOutcomeContract.Merged,
            CostYieldKind.Abandoned or CostYieldKind.Reverted => CostSessionOutcomeContract.Abandoned,
            _ => CostSessionOutcomeContract.Open
        };
    }
}
