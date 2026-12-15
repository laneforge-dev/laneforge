using Laneforge.App.Costs.Budgets.Models;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Budgets;

internal static class BudgetPeriods
{
    public const double MinimumElapsedShare = 0.05;
    public const int MaximumPeriods = 3;

    public static int Limits(BudgetSettings settings, DateTimeOffset now, TimeSpan utcOffset, Span<BudgetPeriodBounds> destination)
    {
        var count = 0;
        if (settings.DailyUsd is > 0 and var daily)
        {
            destination[count++] = Bounds(BudgetPeriodContract.Day, daily, settings.DailyAtLimit, now, utcOffset);
        }

        if (settings.WeeklyUsd is > 0 and var weekly)
        {
            destination[count++] = Bounds(BudgetPeriodContract.Week, weekly, settings.WeeklyAtLimit, now, utcOffset);
        }

        if (settings.MonthlyUsd is > 0 and var monthly)
        {
            destination[count++] = Bounds(BudgetPeriodContract.Month, monthly, settings.MonthlyAtLimit, now, utcOffset);
        }

        return count;
    }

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

    public static double Projected(BudgetPeriodBounds bounds, double spentUsd, DateTimeOffset now)
    {
        var share = (now - bounds.Start).TotalSeconds / (bounds.End - bounds.Start).TotalSeconds;
        return share >= MinimumElapsedShare ? spentUsd / share : spentUsd;
    }

    public static BudgetStateContract StateOf(double limitUsd, double spentUsd, double projectedUsd, int warnAtPercent) =>
        spentUsd >= limitUsd ? BudgetStateContract.Over
        : spentUsd >= WarnThreshold(limitUsd, warnAtPercent) || projectedUsd >= limitUsd ? BudgetStateContract.Warn
        : BudgetStateContract.Under;

    public static double WarnThreshold(double limitUsd, int warnAtPercent) => limitUsd * warnAtPercent / 100.0;
}
