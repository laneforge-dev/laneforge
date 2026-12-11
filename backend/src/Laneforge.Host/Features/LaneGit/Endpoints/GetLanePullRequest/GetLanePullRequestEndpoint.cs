using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.GetLanePullRequest;

internal sealed class GetLanePullRequestEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Repositories.LanePullRequest,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new GetLanePullRequestQuery(repositoryId, Uri.UnescapeDataString(laneId)),
                        cancellationToken)))
            .WithName("GetLanePullRequest")
            .WithTags("LaneGit")
            .Produces<LanePullRequestStatusContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
