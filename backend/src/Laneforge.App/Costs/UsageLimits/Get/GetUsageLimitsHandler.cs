using Laneforge.Contracts.Costs.Responses;
using Mediator;

namespace Laneforge.App.Costs.UsageLimits.Get;

internal sealed class GetUsageLimitsHandler(UsageLimitsView view) : IQueryHandler<GetUsageLimitsQuery, GetUsageLimitsResponse>
{
    public ValueTask<GetUsageLimitsResponse> Handle(GetUsageLimitsQuery query, CancellationToken cancellationToken) => ValueTask.FromResult(view.Read());
}
