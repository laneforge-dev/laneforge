using Laneforge.Contracts.Features.Radar.Endpoints.GetLaneDiff;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneDiff;

internal sealed class GetLaneDiffEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Repositories.LaneDiff,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new GetLaneDiffQuery(repositoryId, Uri.UnescapeDataString(laneId)),
                        cancellationToken)))
            .WithName("GetLaneDiff")
            .WithTags("Radar")
            .Produces<GetLaneDiffResponse>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
