using Laneforge.Contracts.Features.Health.Endpoints.GetHealth;
using Laneforge.Host.Features.Health.Options;

namespace Laneforge.Host.Features.Health.Endpoints.GetHealth;

internal sealed class GetHealthQueryHandler(IOptions<HealthOptions> options) : IQueryHandler<GetHealthQuery, GetHealthResponse>
{
    private const string HealthyStatus = "ok";

    public ValueTask<GetHealthResponse> Handle(GetHealthQuery query, CancellationToken cancellationToken) =>
        ValueTask.FromResult(new GetHealthResponse(HealthyStatus, options.Value.Version));
}
