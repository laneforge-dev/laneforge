using Laneforge.Contracts.Features.LaneDeletions.Endpoints.DeleteLane;
using Laneforge.Contracts.Features.LaneDeletions.Models;

namespace Laneforge.Host.Features.LaneDeletions.Endpoints.DeleteLane;

internal sealed class DeleteLaneEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Repositories.LaneDeletion,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromBody] DeleteLaneRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new DeleteLaneCommand(repositoryId, Uri.UnescapeDataString(laneId), request),
                        cancellationToken)))
            .WithName("DeleteLane")
            .WithTags("LaneDeletion")
            .Produces<LaneDeletionResultContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
