using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.MergeLaneLocally;

internal sealed class MergeLaneLocallyEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Repositories.LaneGitMergeLocally,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new MergeLaneLocallyCommand(repositoryId, Uri.UnescapeDataString(laneId)),
                        cancellationToken)))
            .WithName("MergeLaneLocally")
            .WithTags("LaneGit")
            .Produces<LaneGitResultContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
