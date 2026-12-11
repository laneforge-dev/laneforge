using Laneforge.Contracts.Features.LaneGit.Endpoints.CommitLaneChanges;
using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.CommitLaneChanges;

internal sealed class CommitLaneChangesEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Repositories.LaneGitCommit,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromBody] CommitLaneChangesRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new CommitLaneChangesCommand(repositoryId, Uri.UnescapeDataString(laneId), request.Message ?? string.Empty, request.Paths ?? []),
                        cancellationToken)))
            .WithName("CommitLaneChanges")
            .WithTags("LaneGit")
            .Produces<LaneGitResultContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
