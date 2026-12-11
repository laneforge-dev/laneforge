using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.GetLaneGitStatus;

internal sealed class GetLaneGitStatusEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Repositories.LaneGit,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new GetLaneGitStatusQuery(repositoryId, Uri.UnescapeDataString(laneId)),
                        cancellationToken)))
            .WithName("GetLaneGitStatus")
            .WithTags("LaneGit")
            .Produces<LaneGitStatusContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
