using Laneforge.App.Media.Content;
using Laneforge.App.Media.List;
using Laneforge.App.Media.Open;
using Laneforge.App.Media.Reveal;
using Laneforge.Contracts.Media.Models;
using Laneforge.Contracts.Media.Responses;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Media;

internal static class MediaEndpoints
{
    private const string ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; sandbox";

    public static IEndpointRouteBuilder MapMediaEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(AgentRoute.Typed(ApiRoutes.Agents.Media), static async (
                    [FromRoute] Guid agentId,
                    [FromQuery] AgentMediaKindContract? kind,
                    [FromQuery] string[]? source,
                    [FromQuery] string? q,
                    [FromQuery] string? before,
                    [FromQuery] Guid? around,
                    [FromQuery] int? limit,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                await mediator.Send(new GetAgentMediaQuery(agentId, kind, source ?? [], q, before, around, limit), cancellationToken))
            .WithName("GetAgentMedia").WithTags("Media").Produces<GetAgentMediaResponse>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        endpoints.MapGet(AgentRoute.Typed(ApiRoutes.Agents.MediaContent), static async ([FromRoute] Guid agentId, [FromRoute] Guid mediaId, HttpResponse response, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    var media = await mediator.Send(new GetAgentMediaContentQuery(agentId, mediaId), cancellationToken);
                    response.Headers.XContentTypeOptions = "nosniff";
                    response.Headers.ContentSecurityPolicy = ContentSecurityPolicy;
                    return TypedResults.Stream(media.Content, media.MediaType, enableRangeProcessing: true);
                })
            .WithName("GetAgentMediaContent").WithTags("Media").Produces(StatusCodes.Status200OK).ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        endpoints.MapPost(AgentRoute.Typed(ApiRoutes.Agents.MediaOpen), static async ([FromRoute] Guid agentId, [FromRoute] Guid mediaId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new OpenAgentMediaCommand(agentId, mediaId), cancellationToken);
                    return TypedResults.NoContent();
                })
            .WithName("OpenAgentMedia").WithTags("Media").Produces(StatusCodes.Status204NoContent).ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        endpoints.MapPost(AgentRoute.Typed(ApiRoutes.Agents.MediaReveal), static async ([FromRoute] Guid agentId, [FromRoute] Guid mediaId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new RevealAgentMediaCommand(agentId, mediaId), cancellationToken);
                    return TypedResults.NoContent();
                })
            .WithName("RevealAgentMedia").WithTags("Media").Produces(StatusCodes.Status204NoContent).ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        return endpoints;
    }
}
