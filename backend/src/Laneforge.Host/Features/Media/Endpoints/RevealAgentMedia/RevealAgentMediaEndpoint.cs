namespace Laneforge.Host.Features.Media.Endpoints.RevealAgentMedia;

internal sealed class RevealAgentMediaEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Agents.MediaReveal,
                async (
                    [FromRoute] Guid agentId,
                    [FromRoute] Guid mediaId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new RevealAgentMediaCommand(agentId, mediaId), cancellationToken);
                    return TypedResults.NoContent();
                })
            .WithName("RevealAgentMedia")
            .WithTags("Media")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status410Gone);
    }
}
