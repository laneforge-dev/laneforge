using Laneforge.App.Costs.Budgets;
using Laneforge.Contracts.Events;

namespace Laneforge.App.Sessions.Mapping;

internal static class BudgetReachedMapping
{
    public static BudgetReachedEvent From(BudgetCrossing crossing) =>
        new(crossing.SessionId, crossing.LaneId, crossing.Period, crossing.LimitUsd, crossing.SpentUsd, crossing.State, crossing.AtLimit);
}
