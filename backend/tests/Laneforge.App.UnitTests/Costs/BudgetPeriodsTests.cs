using Laneforge.App.Costs.Budgets;
using Laneforge.App.Costs.Budgets.Models;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.UnitTests.Costs;

public sealed class BudgetPeriodsTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Limits_lists_configured_periods_with_their_own_action()
    {
        var settings = new BudgetSettings { DailyUsd = 10, WeeklyUsd = 100, WeeklyAtLimit = BudgetLimitActionContract.Warn, MonthlyUsd = 8, MonthlyAtLimit = BudgetLimitActionContract.Stop };
        Span<BudgetPeriodBounds> limits = stackalloc BudgetPeriodBounds[BudgetPeriods.MaximumPeriods];

        var count = BudgetPeriods.Limits(settings, Now, TimeSpan.Zero, limits);

        count.Should().Be(3);
        limits[0].Period.Should().Be(BudgetPeriodContract.Day);
        limits[0].AtLimit.Should().Be(BudgetLimitActionContract.Block);
        limits[1].AtLimit.Should().Be(BudgetLimitActionContract.Warn);
        limits[2].AtLimit.Should().Be(BudgetLimitActionContract.Stop);
        limits[2].LimitUsd.Should().Be(8);
    }

    [Fact]
    public void Limits_is_empty_without_budgets()
    {
        Span<BudgetPeriodBounds> limits = stackalloc BudgetPeriodBounds[BudgetPeriods.MaximumPeriods];

        BudgetPeriods.Limits(new BudgetSettings(), Now, TimeSpan.Zero, limits).Should().Be(0);
    }

    [Fact]
    public void Week_starts_on_monday_in_local_time()
    {
        var bounds = BudgetPeriods.Bounds(BudgetPeriodContract.Week, 1, BudgetLimitActionContract.Block, Now, TimeSpan.FromHours(2));

        bounds.Start.Should().Be(new DateTimeOffset(2026, 11, 23, 0, 0, 0, TimeSpan.FromHours(2)));
        bounds.End.Should().Be(bounds.Start.AddDays(7));
    }

    [Fact]
    public void Day_follows_the_local_offset()
    {
        var bounds = BudgetPeriods.Bounds(BudgetPeriodContract.Day, 1, BudgetLimitActionContract.Block, new DateTimeOffset(2026, 11, 25, 22, 0, 0, TimeSpan.Zero), TimeSpan.FromHours(5) + TimeSpan.FromMinutes(45));

        bounds.Start.Should().Be(new DateTimeOffset(2026, 11, 26, 0, 0, 0, TimeSpan.FromMinutes(345)));
        bounds.End.Should().Be(bounds.Start.AddDays(1));
    }

    [Fact]
    public void Month_is_the_local_calendar_month()
    {
        var bounds = BudgetPeriods.Bounds(BudgetPeriodContract.Month, 1, BudgetLimitActionContract.Block, new DateTimeOffset(2026, 11, 30, 23, 0, 0, TimeSpan.Zero), TimeSpan.FromHours(2));

        bounds.Start.Should().Be(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.FromHours(2)));
        bounds.End.Should().Be(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.FromHours(2)));
    }

    [Fact]
    public void Projection_scales_spend_to_the_whole_period()
    {
        var bounds = BudgetPeriods.Bounds(BudgetPeriodContract.Day, 10, BudgetLimitActionContract.Block, Now, TimeSpan.Zero);

        BudgetPeriods.Projected(bounds, 4, Now).Should().Be(8);
    }

    [Fact]
    public void Projection_is_the_spend_before_the_minimum_elapsed_share()
    {
        var bounds = BudgetPeriods.Bounds(BudgetPeriodContract.Day, 10, BudgetLimitActionContract.Block, Now, TimeSpan.Zero);

        BudgetPeriods.Projected(bounds, 4, bounds.Start.AddMinutes(30)).Should().Be(4);
    }

    [Theory]
    [InlineData(10, 10, 10, BudgetStateContract.Over)]
    [InlineData(10, 8, 9, BudgetStateContract.Warn)]
    [InlineData(10, 2, 11, BudgetStateContract.Warn)]
    [InlineData(10, 2, 4, BudgetStateContract.Under)]
    public void State_warns_at_the_threshold_or_a_projected_overrun(double limit, double spent, double projected, BudgetStateContract expected) =>
        BudgetPeriods.StateOf(limit, spent, projected, BudgetSettings.DefaultWarnAtPercent).Should().Be(expected);

    [Theory]
    [InlineData(50, 5, BudgetStateContract.Warn)]
    [InlineData(90, 8, BudgetStateContract.Under)]
    [InlineData(90, 9, BudgetStateContract.Warn)]
    public void State_uses_the_configured_warn_threshold(int warnAtPercent, double spent, BudgetStateContract expected) =>
        BudgetPeriods.StateOf(10, spent, spent, warnAtPercent).Should().Be(expected);
}
