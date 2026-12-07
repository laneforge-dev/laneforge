using Laneforge.Contracts.Features.UsageLimits.Endpoints.GetUsageLimits;

namespace Laneforge.Host.Features.UsageLimits.Endpoints.GetUsageLimits;

internal sealed class GetUsageLimitsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.UsageLimits.Collection,
                async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new GetUsageLimitsQuery(), cancellationToken)))
            .WithName("GetUsageLimits")
            .WithTags("UsageLimits")
            .Produces<GetUsageLimitsResponse>()
            .ProducesStandardErrors();
    }
}
