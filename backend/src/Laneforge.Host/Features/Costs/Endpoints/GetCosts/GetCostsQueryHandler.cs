using Laneforge.Contracts.Features.Costs.Models;
using Laneforge.Host.Features.Costs.Services;

namespace Laneforge.Host.Features.Costs.Endpoints.GetCosts;

internal sealed class GetCostsQueryHandler(CostReportService reports, TimeProvider timeProvider)
    : IQueryHandler<GetCostsQuery, CostSummaryContract>
{
    public const int DefaultDays = 30;

    public async ValueTask<CostSummaryContract> Handle(GetCostsQuery query, CancellationToken cancellationToken)
    {
        var to = query.To ?? timeProvider.GetUtcNow();
        var from = query.From ?? to.AddDays(-DefaultDays);
        return await reports.BuildAsync(from, to, TimeSpan.FromMinutes(query.TimeZoneOffsetMinutes), query.RepositoryId, query.Vendor, cancellationToken);
    }
}
