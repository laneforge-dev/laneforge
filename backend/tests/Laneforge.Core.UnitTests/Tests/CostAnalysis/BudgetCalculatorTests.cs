using Laneforge.Core.CostAnalysis.Budgets;
using static Laneforge.Core.UnitTests.Tests.CostAnalysis.CostTestData;

namespace Laneforge.Core.UnitTests.Tests.CostAnalysis;

public sealed class BudgetCalculatorTests
{
    [Fact]
    public void Evaluate_Should_ReturnStatusPerLimit_WithProjection()
    {
        var session = Session();
        var records = new[]
        {
            Record(session, 4, at: Now.AddHours(-2)),
            Record(session, 3, at: Now.AddDays(-2)),
            Record(session, 50, at: Now.AddDays(-40))
        };

        var statuses = BudgetCalculator.Evaluate(new BudgetSettings(10, 100, 8, null), records, Now, TimeSpan.Zero);

        statuses.Select(status => status.Period).Should().Equal(BudgetPeriod.Day, BudgetPeriod.Week, BudgetPeriod.Month);
        var day = statuses[0];
        day.SpentUsd.Should().Be(4);
        day.ProjectedUsd.Should().Be(8);
        day.State.Should().Be(BudgetState.Under);
        statuses[1].SpentUsd.Should().Be(7);
        statuses[2].State.Should().Be(BudgetState.Warn);
    }

    [Theory]
    [InlineData(10, 10, 10, "Over")]
    [InlineData(10, 8, 9, "Warn")]
    [InlineData(10, 2, 11, "Warn")]
    [InlineData(10, 2, 4, "Under")]
    public void StateOf_Should_WarnAtEightyPercentOrProjectedOverrun(double limit, double spent, double projected, string expected) =>
        BudgetCalculator.StateOf(limit, spent, projected).ToString().Should().Be(expected);

    [Theory]
    [InlineData(50, 5, "Warn")]
    [InlineData(90, 8, "Under")]
    [InlineData(90, 9, "Warn")]
    public void StateOf_Should_UseConfiguredWarnThreshold(int warnAtPercent, double spent, string expected) =>
        BudgetCalculator.StateOf(10, spent, spent, warnAtPercent).ToString().Should().Be(expected);

    [Fact]
    public void PeriodBounds_Should_StartWeekOnMondayInLocalTime()
    {
        var (start, end) = BudgetCalculator.PeriodBounds(BudgetPeriod.Week, Now, TimeSpan.FromHours(2));

        start.Should().Be(new DateTimeOffset(2026, 11, 23, 0, 0, 0, TimeSpan.FromHours(2)));
        end.Should().Be(start.AddDays(7));
        BudgetCalculator.Evaluate(BudgetSettings.None, [], Now, TimeSpan.Zero).Should().BeEmpty();
    }
}
