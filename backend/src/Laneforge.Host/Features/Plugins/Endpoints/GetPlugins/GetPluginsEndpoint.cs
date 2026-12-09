using Laneforge.Contracts.Features.Plugins.Endpoints.GetPlugins;

namespace Laneforge.Host.Features.Plugins.Endpoints.GetPlugins;

internal sealed class GetPluginsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Plugins.Collection,
                async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new GetPluginsQuery(), cancellationToken)))
            .WithName("GetPlugins")
            .WithTags("Plugins")
            .Produces<GetPluginsResponse>()
            .ProducesStandardErrors();
    }
}
