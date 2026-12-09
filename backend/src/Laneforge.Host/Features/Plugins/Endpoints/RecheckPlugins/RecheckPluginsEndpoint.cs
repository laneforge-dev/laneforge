using Laneforge.Contracts.Features.Plugins.Endpoints.GetPlugins;

namespace Laneforge.Host.Features.Plugins.Endpoints.RecheckPlugins;

internal sealed class RecheckPluginsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Plugins.Recheck,
                async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new RecheckPluginsCommand(), cancellationToken)))
            .WithName("RecheckPlugins")
            .WithTags("Plugins")
            .Produces<GetPluginsResponse>()
            .ProducesStandardErrors();
    }
}
