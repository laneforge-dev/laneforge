using Laneforge.Contracts.Features.Radar.Endpoints.GetLaneFile;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneFile;

internal sealed class GetLaneFileEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Repositories.LaneFile,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromQuery] string? path,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new GetLaneFileQuery(repositoryId, Uri.UnescapeDataString(laneId), path ?? string.Empty),
                        cancellationToken)))
            .WithName("GetLaneFile")
            .WithTags("Radar")
            .Produces<GetLaneFileResponse>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
