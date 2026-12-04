using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.CostAnalysis.Budgets;

internal static class BudgetCalculator
{
    public const double MinimumElapsedShare = 0.05;

    public static IReadOnlyList<BudgetStatus> Evaluate(
        BudgetSettings settings,
        IReadOnlyList<CostRecord> records,
        DateTimeOffset now,
        TimeSpan utcOffset)
    {
        List<BudgetStatus> statuses = [];
        foreach (var (period, limit) in Limits(settings))
        {
            var (start, end) = PeriodBounds(period, now, utcOffset);
            var spent = records
                .Where(record => record.OccurredAt >= start && record.OccurredAt < end)
                .Sum(record => record.CostUsd ?? 0);
            statuses.Add(Status(period, limit, spent, start, end, now, settings.WarnAtPercent));
        }

        return statuses;
    }

    public static DateTimeOffset? EarliestPeriodStart(BudgetSettings settings, DateTimeOffset now, TimeSpan utcOffset) =>
        Limits(settings).Select(limit => (DateTimeOffset?)PeriodBounds(limit.Period, now, utcOffset).Start).Min();

    public static BudgetState StateOf(double limit, double spent, double projected, int warnAtPercent = BudgetSettings.DefaultWarnAtPercent) =>
        spent >= limit ? BudgetState.Over
        : spent >= limit * warnAtPercent / 100.0 || projected >= limit ? BudgetState.Warn
        : BudgetState.Under;

    public static (DateTimeOffset Start, DateTimeOffset End) PeriodBounds(BudgetPeriod period, DateTimeOffset now, TimeSpan utcOffset)
    {
        var local = now.ToOffset(utcOffset);
        var day = new DateTimeOffset(local.Year, local.Month, local.Day, 0, 0, 0, utcOffset);
        return period switch
        {
            BudgetPeriod.Day => (day, day.AddDays(1)),
            BudgetPeriod.Week => WeekBounds(day),
            _ => (new DateTimeOffset(local.Year, local.Month, 1, 0, 0, 0, utcOffset),
                new DateTimeOffset(local.Year, local.Month, 1, 0, 0, 0, utcOffset).AddMonths(1))
        };
    }

    private static (DateTimeOffset Start, DateTimeOffset End) WeekBounds(DateTimeOffset day)
    {
        var sinceMonday = ((int)day.DayOfWeek + 6) % 7;
        var start = day.AddDays(-sinceMonday);
        return (start, start.AddDays(7));
    }

    private static BudgetStatus Status(
        BudgetPeriod period,
        double limit,
        double spent,
        DateTimeOffset start,
        DateTimeOffset end,
        DateTimeOffset now,
        int warnAtPercent)
    {
        var share = (now - start).TotalSeconds / (end - start).TotalSeconds;
        var projected = share >= MinimumElapsedShare ? spent / share : spent;
        return new BudgetStatus(period, limit, spent, projected, StateOf(limit, spent, projected, warnAtPercent), start, end);
    }

    private static IEnumerable<(BudgetPeriod Period, double Limit)> Limits(BudgetSettings settings)
    {
        if (settings.DailyUsd is > 0 and var daily)
        {
            yield return (BudgetPeriod.Day, daily);
        }

        if (settings.WeeklyUsd is > 0 and var weekly)
        {
            yield return (BudgetPeriod.Week, weekly);
        }

        if (settings.MonthlyUsd is > 0 and var monthly)
        {
            yield return (BudgetPeriod.Month, monthly);
        }
    }
}
