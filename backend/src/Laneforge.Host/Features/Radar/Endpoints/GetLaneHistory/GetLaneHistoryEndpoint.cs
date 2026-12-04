using Laneforge.Contracts.Features.Radar.Endpoints.GetLaneHistory;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneHistory;

internal sealed class GetLaneHistoryEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Repositories.LaneHistory,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new GetLaneHistoryQuery(repositoryId, Uri.UnescapeDataString(laneId)),
                        cancellationToken)))
            .WithName("GetLaneHistory")
            .WithTags("Radar")
            .Produces<GetLaneHistoryResponse>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
