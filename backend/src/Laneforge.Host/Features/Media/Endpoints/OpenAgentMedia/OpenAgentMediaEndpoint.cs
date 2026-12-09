namespace Laneforge.Host.Features.Media.Endpoints.OpenAgentMedia;

internal sealed class OpenAgentMediaEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Agents.MediaOpen,
                async (
                    [FromRoute] Guid agentId,
                    [FromRoute] Guid mediaId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new OpenAgentMediaCommand(agentId, mediaId), cancellationToken);
                    return TypedResults.NoContent();
                })
            .WithName("OpenAgentMedia")
            .WithTags("Media")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status410Gone);
    }
}
