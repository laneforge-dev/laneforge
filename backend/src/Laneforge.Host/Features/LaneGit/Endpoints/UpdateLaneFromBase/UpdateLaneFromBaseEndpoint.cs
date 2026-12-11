using Laneforge.Contracts.Features.LaneGit.Endpoints.SyncLane;
using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.UpdateLaneFromBase;

internal sealed class UpdateLaneFromBaseEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Repositories.LaneGitUpdate,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromBody] SyncLaneRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new UpdateLaneFromBaseCommand(repositoryId, Uri.UnescapeDataString(laneId), request.KeepConflicts),
                        cancellationToken)))
            .WithName("UpdateLaneFromBase")
            .WithTags("LaneGit")
            .Produces<LaneGitResultContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
