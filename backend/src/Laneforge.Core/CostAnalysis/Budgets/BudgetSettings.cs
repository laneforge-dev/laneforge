namespace Laneforge.Core.CostAnalysis.Budgets;

internal sealed record BudgetSettings(
    double? DailyUsd,
    double? WeeklyUsd,
    double? MonthlyUsd,
    double? PerAgentUsd,
    int WarnAtPercent = BudgetSettings.DefaultWarnAtPercent,
    BudgetLimitAction AtLimit = BudgetLimitAction.WarnOnly)
{
    public const int DefaultWarnAtPercent = 80;
    public const int MinimumWarnAtPercent = 10;
    public const int MaximumWarnAtPercent = 100;

    public static BudgetSettings None { get; } = new(null, null, null, null);
}
