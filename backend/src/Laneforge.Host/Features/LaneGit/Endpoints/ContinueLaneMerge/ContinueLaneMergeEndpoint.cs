using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.ContinueLaneMerge;

internal sealed class ContinueLaneMergeEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Repositories.LaneGitMergeContinue,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new ContinueLaneMergeCommand(repositoryId, Uri.UnescapeDataString(laneId)),
                        cancellationToken)))
            .WithName("ContinueLaneMerge")
            .WithTags("LaneGit")
            .Produces<LaneGitResultContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
