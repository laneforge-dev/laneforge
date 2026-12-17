using System.Text.Json.Serialization;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.Contracts.Events;

public sealed record BudgetReachedEvent(
    Guid SessionId,
    Guid LaneId,
    BudgetPeriodContract? Period,
    double LimitUsd,
    double SpentUsd,
    BudgetStateContract State,
    BudgetLimitActionContract AtLimit) : IClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.BudgetReached;
}
