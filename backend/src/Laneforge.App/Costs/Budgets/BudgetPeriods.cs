using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Budgets;

internal static class BudgetPeriods
{
    public const int MaximumPeriods = 3;

    public static BudgetPeriodBounds Bounds(BudgetPeriodContract period, double limitUsd, BudgetLimitActionContract atLimit, DateTimeOffset now, TimeSpan utcOffset)
    {
        var local = now.ToOffset(utcOffset);
        var day = new DateTimeOffset(local.Year, local.Month, local.Day, 0, 0, 0, utcOffset);
        switch (period)
        {
            case BudgetPeriodContract.Day:
                return new BudgetPeriodBounds(period, limitUsd, atLimit, day, day.AddDays(1));
            case BudgetPeriodContract.Week:
                var sinceMonday = ((int)day.DayOfWeek + 6) % 7;
                var weekStart = day.AddDays(-sinceMonday);
                return new BudgetPeriodBounds(period, limitUsd, atLimit, weekStart, weekStart.AddDays(7));
            default:
                var monthStart = new DateTimeOffset(local.Year, local.Month, 1, 0, 0, 0, utcOffset);
                return new BudgetPeriodBounds(period, limitUsd, atLimit, monthStart, monthStart.AddMonths(1));
        }
    }

    public static BudgetStateContract StateOf(double limitUsd, double spentUsd, double projectedUsd, int warnAtPercent) =>
        spentUsd >= limitUsd ? BudgetStateContract.Over
        : spentUsd >= WarnThreshold(limitUsd, warnAtPercent) || projectedUsd >= limitUsd ? BudgetStateContract.Warn
        : BudgetStateContract.Under;

    public static double WarnThreshold(double limitUsd, int warnAtPercent) => limitUsd * warnAtPercent / 100.0;
}
