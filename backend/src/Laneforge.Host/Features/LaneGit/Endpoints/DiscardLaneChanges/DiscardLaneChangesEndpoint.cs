using Laneforge.Contracts.Features.LaneGit.Endpoints.DiscardLaneChanges;
using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.DiscardLaneChanges;

internal sealed class DiscardLaneChangesEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Repositories.LaneGitDiscard,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromBody] DiscardLaneChangesRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new DiscardLaneChangesCommand(repositoryId, Uri.UnescapeDataString(laneId), request.Paths ?? []),
                        cancellationToken)))
            .WithName("DiscardLaneChanges")
            .WithTags("LaneGit")
            .Produces<LaneGitResultContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
