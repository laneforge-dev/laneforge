namespace Laneforge.Host.Features.Media.Endpoints.GetAgentMediaContent;

internal sealed class GetAgentMediaContentEndpoint : IEndpoint
{
    private const string ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; sandbox";

    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Agents.MediaContent,
                async (
                    [FromRoute] Guid agentId,
                    [FromRoute] Guid mediaId,
                    HttpResponse response,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                {
                    var media = await mediator.Send(new GetAgentMediaContentQuery(agentId, mediaId), cancellationToken);
                    response.Headers.XContentTypeOptions = "nosniff";
                    response.Headers.ContentSecurityPolicy = ContentSecurityPolicy;
                    return TypedResults.Stream(media.Content, media.MediaType);
                })
            .WithName("GetAgentMediaContent")
            .WithTags("Media")
            .Produces(StatusCodes.Status200OK)
            .ProducesStandardErrors(StatusCodes.Status404NotFound);
    }
}
