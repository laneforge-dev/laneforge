using Laneforge.App.Costs.Budgets;
using Laneforge.App.Costs.Persistence;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.UnitTests.Costs;

public sealed class BudgetLedgerTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    private readonly BudgetLedger _ledger = new();

    [Theory]
    [InlineData(5, 45)]
    [InlineData(-3, -30)]
    public void Day_bounds_at_quarter_hour_offsets_split_on_the_local_midnight(int hours, int minutes)
    {
        var offset = new TimeSpan(hours, minutes, 0);
        var bounds = BudgetPeriods.Bounds(BudgetPeriodContract.Day, 10, BudgetLimitActionContract.Block, Now, offset);
        _ledger.Add(bounds.Start.AddSeconds(-1), 1);
        _ledger.Add(bounds.Start, 2);
        _ledger.Add(bounds.End.AddSeconds(-1), 4);
        _ledger.Add(bounds.End, 8);

        _ledger.Sum(bounds.Start, bounds.End).Should().Be(6);
    }

    [Fact]
    public void Month_boundary_separates_the_months()
    {
        var offset = TimeSpan.FromHours(2);
        var december = BudgetPeriods.Bounds(BudgetPeriodContract.Month, 10, BudgetLimitActionContract.Block, new DateTimeOffset(2026, 12, 5, 0, 0, 0, offset), offset);
        _ledger.Add(new DateTimeOffset(2026, 11, 30, 23, 59, 0, offset), 1);
        _ledger.Add(new DateTimeOffset(2026, 12, 1, 0, 0, 0, offset), 2);

        _ledger.Sum(december.Start, december.End).Should().Be(2);
    }

    [Fact]
    public void Values_older_than_the_retention_are_dropped_on_reset()
    {
        CostLedgerRow[] rows =
        [
            new() { Bucket = BudgetLedger.BucketOf(Now.AddDays(-46)), CostUsd = 100 },
            new() { Bucket = BudgetLedger.BucketOf(Now.AddDays(-2)), CostUsd = 3 }
        ];

        _ledger.Reset(Now, rows);

        _ledger.Sum(Now.AddDays(-60), Now.AddMinutes(15)).Should().Be(3);
    }

    [Fact]
    public void Late_events_are_added_to_their_own_bucket()
    {
        _ledger.Add(Now, 1);
        _ledger.Add(Now.AddDays(-3), 2);

        _ledger.Sum(Now.AddDays(-3), Now.AddDays(-3).AddMinutes(15)).Should().Be(2);
        _ledger.Sum(Now.AddDays(-4), Now.AddMinutes(15)).Should().Be(3);
    }

    [Fact]
    public void A_newer_value_replaces_the_slot_of_one_older_than_the_ring()
    {
        _ledger.Add(Now.AddDays(-BudgetLedger.RetainedDays), 5);
        _ledger.Add(Now, 1);

        _ledger.Sum(Now, Now.AddMinutes(15)).Should().Be(1);
    }
}
