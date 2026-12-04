using Laneforge.Contracts.Features.Repositories.Endpoints.GetRepositoryBranches;

namespace Laneforge.Host.Features.Repositories.Endpoints.GetRepositoryBranches;

internal sealed class GetRepositoryBranchesEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Repositories.Branches,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new GetRepositoryBranchesQuery(repositoryId), cancellationToken)))
            .WithName("GetRepositoryBranches")
            .WithTags("Repositories")
            .Produces<GetRepositoryBranchesResponse>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound);
    }
}
