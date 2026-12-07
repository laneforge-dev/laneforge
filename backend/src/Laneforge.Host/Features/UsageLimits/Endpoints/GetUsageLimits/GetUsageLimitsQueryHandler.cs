using Laneforge.Contracts.Features.UsageLimits.Endpoints.GetUsageLimits;
using Laneforge.Host.Features.UsageLimits.Services;

namespace Laneforge.Host.Features.UsageLimits.Endpoints.GetUsageLimits;

internal sealed class GetUsageLimitsQueryHandler(UsageLimitsService usageLimits)
    : IQueryHandler<GetUsageLimitsQuery, GetUsageLimitsResponse>
{
    public async ValueTask<GetUsageLimitsResponse> Handle(GetUsageLimitsQuery query, CancellationToken cancellationToken) =>
        new(await usageLimits.GetAllAsync(cancellationToken));
}
