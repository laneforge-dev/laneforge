using Laneforge.Contracts.Features.LaneGit.Endpoints.MergePullRequest;
using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.MergePullRequest;

internal sealed class MergePullRequestEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Repositories.LanePullRequestMerge,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromBody] MergePullRequestRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new MergePullRequestCommand(repositoryId, Uri.UnescapeDataString(laneId), request.Method, request.DeleteBranch),
                        cancellationToken)))
            .WithName("MergePullRequest")
            .WithTags("LaneGit")
            .Produces<LaneGitResultContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status424FailedDependency)
            .ProducesProblem(StatusCodes.Status502BadGateway);
    }
}
