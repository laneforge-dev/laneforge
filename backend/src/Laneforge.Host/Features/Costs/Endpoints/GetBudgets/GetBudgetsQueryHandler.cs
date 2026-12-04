using Laneforge.Contracts.Features.Costs.Models;
using Laneforge.Host.Features.Costs.Services;

namespace Laneforge.Host.Features.Costs.Endpoints.GetBudgets;

internal sealed class GetBudgetsQueryHandler(BudgetReportService reports) : IQueryHandler<GetBudgetsQuery, BudgetStatusContract[]>
{
    public async ValueTask<BudgetStatusContract[]> Handle(GetBudgetsQuery query, CancellationToken cancellationToken) =>
        await reports.ReadAsync(TimeSpan.FromMinutes(query.TimeZoneOffsetMinutes), cancellationToken);
}
