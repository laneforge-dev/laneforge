using Laneforge.Contracts.Features.Agents.Endpoints.CreatePullRequest;

namespace Laneforge.Host.Features.Agents.Endpoints.CreatePullRequest;

internal sealed class CreatePullRequestEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Agents.PullRequest,
                async (
                    [FromRoute] Guid agentId,
                    [FromBody] CreatePullRequestRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new CreatePullRequestCommand(agentId, request.Title, request.Body, request.Confirmed),
                        cancellationToken)))
            .WithName("CreatePullRequest")
            .WithTags("Agents")
            .Produces<CreatePullRequestResponse>()
            .ProducesStandardErrors(StatusCodes.Status409Conflict, StatusCodes.Status424FailedDependency)
            .ProducesProblem(StatusCodes.Status502BadGateway);
    }
}
