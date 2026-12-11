using Laneforge.Contracts.Features.Settings.Endpoints.GetEditors;

namespace Laneforge.Host.Features.Settings.Endpoints.GetEditors;

internal sealed class GetEditorsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Settings.Editors,
                async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new GetEditorsQuery(), cancellationToken)))
            .WithName("GetEditors")
            .WithTags("Settings")
            .Produces<GetEditorsResponse>()
            .ProducesStandardErrors();
    }
}
