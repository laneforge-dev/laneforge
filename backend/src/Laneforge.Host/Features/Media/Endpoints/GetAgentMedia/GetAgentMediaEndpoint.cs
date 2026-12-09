using Laneforge.Contracts.Features.Media.Endpoints.GetAgentMedia;

namespace Laneforge.Host.Features.Media.Endpoints.GetAgentMedia;

internal sealed class GetAgentMediaEndpoint : IEndpoint
{
    private const int DefaultLimit = 50;

    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Agents.Media,
                async (
                    [FromRoute] Guid agentId,
                    [FromQuery] string? kind,
                    [FromQuery] string[]? source,
                    [FromQuery] string? q,
                    [FromQuery] string? before,
                    [FromQuery] Guid? around,
                    [FromQuery] int? limit,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new GetAgentMediaQuery(agentId, kind, source ?? [], q, before, around, limit ?? DefaultLimit),
                        cancellationToken)))
            .WithName("GetAgentMedia")
            .WithTags("Media")
            .Produces<GetAgentMediaResponse>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound);
    }
}
