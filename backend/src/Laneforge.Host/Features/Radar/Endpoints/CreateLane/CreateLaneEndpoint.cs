using Laneforge.Contracts.Features.Radar.Endpoints.CreateLane;

namespace Laneforge.Host.Features.Radar.Endpoints.CreateLane;

internal sealed class CreateLaneEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Repositories.Lanes,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromBody] CreateLaneRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                {
                    var lane = await mediator.Send(
                        new CreateLaneCommand(repositoryId, request.Name ?? string.Empty, request.BaseBranch),
                        cancellationToken);
                    var location = ApiRoutes.Repositories.LaneById
                        .Replace("{repositoryId}", repositoryId.ToString())
                        .Replace("{laneId}", Uri.EscapeDataString(lane.Id));
                    return TypedResults.Created(location, lane);
                })
            .WithName("CreateLane")
            .WithTags("Radar")
            .Produces<LaneContract>(StatusCodes.Status201Created)
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
