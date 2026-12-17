using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Budgets;

internal readonly record struct BudgetPeriodBounds(BudgetPeriodContract Period, double LimitUsd, BudgetLimitActionContract AtLimit, DateTimeOffset Start, DateTimeOffset End)
{
    private const double MinimumElapsedShare = 0.05;

    public double Projected(double spentUsd, DateTimeOffset now)
    {
        var share = (now - Start).TotalSeconds / (End - Start).TotalSeconds;
        return share >= MinimumElapsedShare ? spentUsd / share : spentUsd;
    }
}
