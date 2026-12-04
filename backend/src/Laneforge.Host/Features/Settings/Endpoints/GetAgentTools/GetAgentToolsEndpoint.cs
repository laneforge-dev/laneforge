using Laneforge.Contracts.Features.Settings.Endpoints.GetAgentTools;

namespace Laneforge.Host.Features.Settings.Endpoints.GetAgentTools;

internal sealed class GetAgentToolsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Settings.Tools,
                async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new GetAgentToolsQuery(), cancellationToken)))
            .WithName("GetAgentTools")
            .WithTags("Settings")
            .Produces<GetAgentToolsResponse>()
            .ProducesStandardErrors();
    }
}
