using Laneforge.Contracts.Features.Health.Endpoints.GetHealth;

namespace Laneforge.Host.Features.Health.Endpoints.GetHealth;

internal sealed class GetHealthEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Health.Status,
                async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new GetHealthQuery(), cancellationToken)))
            .WithName("GetHealth")
            .WithTags("Health")
            .Produces<GetHealthResponse>()
            .ProducesStandardErrors();
    }
}
