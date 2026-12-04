using Laneforge.Contracts.Features.Costs.Models;

namespace Laneforge.Host.Features.Costs.Endpoints.GetBudgets;

internal sealed record GetBudgetsQuery(int TimeZoneOffsetMinutes) : IQuery<BudgetStatusContract[]>;
