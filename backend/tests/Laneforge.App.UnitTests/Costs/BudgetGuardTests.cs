using Laneforge.App.Costs.Budgets;
using Laneforge.App.Costs.Budgets.Models;
using Laneforge.App.Costs.Persistence;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Contracts.Common;
using Laneforge.Testing.Fakes;

namespace Laneforge.App.UnitTests.Costs;

public sealed class BudgetGuardTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new(Now);
    private readonly InMemorySettings<BudgetSettings> _settings = new(new BudgetSettings());
    private readonly BudgetGuard _guard;

    public BudgetGuardTests()
    {
        _guard = new BudgetGuard(_settings, _time);
    }

    [Fact]
    public void Defaults_stop_the_run_and_block_periods()
    {
        var settings = new BudgetSettings();

        settings.PerAgentAtLimit.Should().Be(BudgetLimitActionContract.Stop);
        settings.DailyAtLimit.Should().Be(BudgetLimitActionContract.Block);
        settings.WeeklyAtLimit.Should().Be(BudgetLimitActionContract.Block);
        settings.MonthlyAtLimit.Should().Be(BudgetLimitActionContract.Block);
        settings.WarnAtPercent.Should().Be(80);
    }

    [Fact]
    public void Current_equals_the_seeded_sums()
    {
        Use(new BudgetSettings { DailyUsd = 10, WeeklyUsd = 100, MonthlyUsd = 8 });
        _guard.Seed(
        [
            Row(Now.AddHours(-2), 4),
            Row(Now.AddDays(-2), 3),
            Row(Now.AddDays(-40), 50)
        ]);

        var statuses = _guard.Current(TimeSpan.Zero);

        statuses.Select(status => status.Period).Should().Equal(BudgetPeriodContract.Day, BudgetPeriodContract.Week, BudgetPeriodContract.Month);
        statuses[0].SpentUsd.Should().Be(4);
        statuses[0].ProjectedUsd.Should().Be(8);
        statuses[0].State.Should().Be(BudgetStateContract.Under);
        statuses[1].SpentUsd.Should().Be(7);
        statuses[2].SpentUsd.Should().Be(7);
        statuses[2].State.Should().Be(BudgetStateContract.Warn);
        statuses[0].AtLimit.Should().Be(BudgetLimitActionContract.Block);
    }

    [Fact]
    public void Record_returns_one_warn_then_one_over_crossing()
    {
        Use(new BudgetSettings { DailyUsd = 10 });

        Record(7).Should().BeEmpty();
        Record(1.5).Should().ContainSingle().Which.Should().Match<BudgetCrossing>(crossing => crossing.State == BudgetStateContract.Warn && crossing.Crossed);
        Record(0.5).Should().BeEmpty();
        Record(2).Should().ContainSingle().Which.Should().Match<BudgetCrossing>(crossing => crossing.State == BudgetStateContract.Over && crossing.Crossed && crossing.Period == BudgetPeriodContract.Day);
        Record(1).Should().BeEmpty();
    }

    [Fact]
    public void Stop_repeats_a_non_crossed_over_entry_while_over()
    {
        Use(new BudgetSettings { DailyUsd = 1, DailyAtLimit = BudgetLimitActionContract.Stop });
        Record(2);

        Record(0.1).Should().ContainSingle().Which.Should().Match<BudgetCrossing>(crossing => !crossing.Crossed && crossing.State == BudgetStateContract.Over);
    }

    [Fact]
    public void Per_agent_crossing_only_when_the_run_passes_the_limit()
    {
        Use(new BudgetSettings { PerAgentUsd = 5, PerAgentAtLimit = BudgetLimitActionContract.Block });

        Record(1, 3, 4).Should().BeEmpty();
        Record(2, 4, 6).Should().ContainSingle().Which.Should().Match<BudgetCrossing>(crossing => crossing.Period == null && crossing.Crossed && crossing.LimitUsd == 5);
        Record(1, 6, 7).Should().BeEmpty();
    }

    [Fact]
    public void Per_agent_stop_repeats_while_the_run_is_over()
    {
        Use(new BudgetSettings { PerAgentUsd = 5 });

        Record(1, 6, 7).Should().ContainSingle().Which.Should().Match<BudgetCrossing>(crossing => crossing.Period == null && !crossing.Crossed && crossing.AtLimit == BudgetLimitActionContract.Stop);
    }

    [Theory]
    [InlineData(BudgetLimitActionContract.Block, true)]
    [InlineData(BudgetLimitActionContract.Stop, true)]
    [InlineData(BudgetLimitActionContract.Warn, false)]
    public void New_work_is_blocked_by_an_over_period_unless_it_only_warns(BudgetLimitActionContract action, bool blocked)
    {
        Use(new BudgetSettings { DailyUsd = 1, DailyAtLimit = action });
        Record(2);

        var act = () => _guard.EnsureNewWorkAllowed(null);

        if (blocked)
        {
            act.Should().Throw<BudgetExceededException>().Which.ErrorCode.Should().Be(ErrorCodes.BudgetExceeded);
        }
        else
        {
            act.Should().NotThrow();
        }
    }

    [Fact]
    public void Per_agent_check_needs_a_continued_run_total()
    {
        Use(new BudgetSettings { PerAgentUsd = 5 });

        _guard.Invoking(guard => guard.EnsureNewWorkAllowed(null)).Should().NotThrow();
        _guard.Invoking(guard => guard.EnsureNewWorkAllowed(4.9)).Should().NotThrow();
        _guard.Invoking(guard => guard.EnsureNewWorkAllowed(5)).Should().Throw<BudgetExceededException>();
    }

    [Fact]
    public void Per_agent_warn_never_blocks()
    {
        Use(new BudgetSettings { PerAgentUsd = 5, PerAgentAtLimit = BudgetLimitActionContract.Warn });

        _guard.Invoking(guard => guard.EnsureNewWorkAllowed(50)).Should().NotThrow();
    }

    [Fact]
    public void A_lowered_limit_applies_immediately()
    {
        Use(new BudgetSettings { DailyUsd = 10 });
        Record(3);
        _guard.EnsureNewWorkAllowed(null);

        Use(new BudgetSettings { DailyUsd = 2 });

        _guard.Invoking(guard => guard.EnsureNewWorkAllowed(null)).Should().Throw<BudgetExceededException>();
    }

    private void Use(BudgetSettings settings) => _settings.SaveAsync(settings, CancellationToken.None).GetAwaiter().GetResult();

    private IReadOnlyList<BudgetCrossing> Record(double cost, double before = 0, double after = 0) =>
        _guard.Record(new BudgetSpend(Guid.NewGuid(), Guid.NewGuid(), before, after, _time.GetUtcNow(), cost));

    private static CostLedgerRow Row(DateTimeOffset at, double cost) => new() { Bucket = BudgetLedger.BucketOf(at), CostUsd = cost };
}
