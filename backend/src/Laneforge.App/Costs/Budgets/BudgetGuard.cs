using Laneforge.App.Abstraction.Costs;
using Laneforge.App.Costs.Budgets.Models;
using Laneforge.App.Costs.Persistence;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Budgets;

[SingletonService(typeof(IBudgetGuard))]
internal sealed class BudgetGuard(ISettings<BudgetSettings> settings, TimeProvider timeProvider) : IBudgetGuard
{
    private readonly Lock _lock = new();
    private readonly BudgetLedger _ledger = new();

    public void EnsureNewWorkAllowed(double? continuedRunUsd)
    {
        var current = settings.Current;
        if (continuedRunUsd is { } runUsd
            && current.PerAgentUsd is > 0 and var runLimit
            && runUsd >= runLimit
            && Blocks(current.PerAgentAtLimit))
        {
            throw BudgetExceededException.Run(runLimit);
        }

        var now = timeProvider.GetUtcNow();
        Span<BudgetPeriodBounds> limits = stackalloc BudgetPeriodBounds[BudgetPeriods.MaximumPeriods];
        var count = BudgetPeriods.Limits(current, now, LocalOffset(now), limits);
        if (count == 0)
        {
            return;
        }

        lock (_lock)
        {
            for (var index = 0; index < count; index++)
            {
                var bounds = limits[index];
                if (Blocks(bounds.AtLimit) && _ledger.Sum(bounds.Start, bounds.End) >= bounds.LimitUsd)
                {
                    throw BudgetExceededException.Period(bounds.Period, bounds.LimitUsd);
                }
            }
        }
    }

    public IReadOnlyList<BudgetStatusContract> Current(TimeSpan utcOffset)
    {
        var now = timeProvider.GetUtcNow();
        var current = settings.Current;
        Span<BudgetPeriodBounds> limits = stackalloc BudgetPeriodBounds[BudgetPeriods.MaximumPeriods];
        var count = BudgetPeriods.Limits(current, now, utcOffset, limits);
        if (count == 0)
        {
            return [];
        }

        var statuses = new BudgetStatusContract[count];
        lock (_lock)
        {
            for (var index = 0; index < count; index++)
            {
                var bounds = limits[index];
                var spent = _ledger.Sum(bounds.Start, bounds.End);
                var projected = BudgetPeriods.Projected(bounds, spent, now);
                statuses[index] = new BudgetStatusContract(
                    bounds.Period,
                    bounds.LimitUsd,
                    bounds.AtLimit,
                    spent,
                    projected,
                    BudgetPeriods.StateOf(bounds.LimitUsd, spent, projected, current.WarnAtPercent),
                    bounds.Start,
                    bounds.End);
            }
        }

        return statuses;
    }

    public IReadOnlyList<BudgetCrossing> Record(BudgetSpend spend)
    {
        var current = settings.Current;
        var now = timeProvider.GetUtcNow();
        List<BudgetCrossing>? crossings = null;
        if (current.PerAgentUsd is > 0 and var runLimit)
        {
            if (spend.RunTotalBeforeUsd < runLimit && spend.RunTotalAfterUsd >= runLimit)
            {
                (crossings ??= []).Add(new BudgetCrossing(spend.SessionId, spend.LaneId, null, runLimit, spend.RunTotalAfterUsd, BudgetStateContract.Over, current.PerAgentAtLimit, true));
            }
            else if (spend.RunTotalBeforeUsd >= runLimit && current.PerAgentAtLimit == BudgetLimitActionContract.Stop)
            {
                (crossings ??= []).Add(new BudgetCrossing(spend.SessionId, spend.LaneId, null, runLimit, spend.RunTotalAfterUsd, BudgetStateContract.Over, current.PerAgentAtLimit, false));
            }
        }

        Span<BudgetPeriodBounds> limits = stackalloc BudgetPeriodBounds[BudgetPeriods.MaximumPeriods];
        var count = BudgetPeriods.Limits(current, now, LocalOffset(now), limits);
        Span<double> before = stackalloc double[BudgetPeriods.MaximumPeriods];
        Span<double> after = stackalloc double[BudgetPeriods.MaximumPeriods];
        lock (_lock)
        {
            for (var index = 0; index < count; index++)
            {
                before[index] = _ledger.Sum(limits[index].Start, limits[index].End);
            }

            _ledger.Add(spend.OccurredAt, spend.CostUsd);
            for (var index = 0; index < count; index++)
            {
                after[index] = _ledger.Sum(limits[index].Start, limits[index].End);
            }
        }

        for (var index = 0; index < count; index++)
        {
            var bounds = limits[index];
            var warn = BudgetPeriods.WarnThreshold(bounds.LimitUsd, current.WarnAtPercent);
            if (before[index] < bounds.LimitUsd && after[index] >= bounds.LimitUsd)
            {
                (crossings ??= []).Add(PeriodCrossing(spend, bounds, after[index], BudgetStateContract.Over, true));
            }
            else if (before[index] < warn && after[index] >= warn && after[index] < bounds.LimitUsd)
            {
                (crossings ??= []).Add(PeriodCrossing(spend, bounds, after[index], BudgetStateContract.Warn, true));
            }
            else if (before[index] >= bounds.LimitUsd && bounds.AtLimit == BudgetLimitActionContract.Stop)
            {
                (crossings ??= []).Add(PeriodCrossing(spend, bounds, after[index], BudgetStateContract.Over, false));
            }
        }

        return crossings ?? [];
    }

    public void Seed(IReadOnlyList<CostLedgerRow> rows)
    {
        lock (_lock)
        {
            _ledger.Reset(timeProvider.GetUtcNow(), rows);
        }
    }

    private static BudgetCrossing PeriodCrossing(BudgetSpend spend, BudgetPeriodBounds bounds, double spent, BudgetStateContract state, bool crossed) =>
        new(spend.SessionId, spend.LaneId, bounds.Period, bounds.LimitUsd, spent, state, bounds.AtLimit, crossed);

    private static bool Blocks(BudgetLimitActionContract action) => action != BudgetLimitActionContract.Warn;

    private TimeSpan LocalOffset(DateTimeOffset now) => timeProvider.LocalTimeZone.GetUtcOffset(now);
}
