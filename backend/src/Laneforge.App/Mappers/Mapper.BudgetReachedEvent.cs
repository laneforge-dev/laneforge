using Laneforge.App.Costs.Budgets;
using Laneforge.Contracts.Events;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static BudgetReachedEvent Map(BudgetCrossing crossing) =>
        new(crossing.SessionId, crossing.LaneId, crossing.Period, crossing.LimitUsd, crossing.SpentUsd, crossing.State, crossing.AtLimit);
}
