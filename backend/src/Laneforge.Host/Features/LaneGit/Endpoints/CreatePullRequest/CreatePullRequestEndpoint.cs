using Laneforge.Contracts.Features.LaneGit.Endpoints.CreatePullRequest;

namespace Laneforge.Host.Features.LaneGit.Endpoints.CreatePullRequest;

internal sealed class CreatePullRequestEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Repositories.LanePullRequest,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromBody] CreatePullRequestRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new CreatePullRequestCommand(
                            repositoryId,
                            Uri.UnescapeDataString(laneId),
                            request.Title,
                            request.Body,
                            request.Draft,
                            request.Confirmed),
                        cancellationToken)))
            .WithName("CreatePullRequest")
            .WithTags("LaneGit")
            .Produces<CreatePullRequestResponse>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status424FailedDependency)
            .ProducesProblem(StatusCodes.Status502BadGateway);
    }
}
