using System.Diagnostics;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Budgets.Models;

internal sealed record BudgetSettings
{
    public const int DefaultWarnAtPercent = 80;
    public const int MinimumWarnAtPercent = 10;
    public const int MaximumWarnAtPercent = 100;

    public double? DailyUsd { get; init; }
    public BudgetLimitActionContract DailyAtLimit { get; init; } = BudgetLimitActionContract.Block;
    public double? WeeklyUsd { get; init; }
    public BudgetLimitActionContract WeeklyAtLimit { get; init; } = BudgetLimitActionContract.Block;
    public double? MonthlyUsd { get; init; }
    public BudgetLimitActionContract MonthlyAtLimit { get; init; } = BudgetLimitActionContract.Block;
    public double? PerAgentUsd { get; init; }
    public BudgetLimitActionContract PerAgentAtLimit { get; init; } = BudgetLimitActionContract.Stop;
    public int WarnAtPercent { get; init; } = DefaultWarnAtPercent;

    public BudgetLimitActionContract AtLimit(BudgetPeriodContract period) => period switch
    {
        BudgetPeriodContract.Day => DailyAtLimit,
        BudgetPeriodContract.Week => WeeklyAtLimit,
        BudgetPeriodContract.Month => MonthlyAtLimit,
        _ => throw new UnreachableException()
    };
}
