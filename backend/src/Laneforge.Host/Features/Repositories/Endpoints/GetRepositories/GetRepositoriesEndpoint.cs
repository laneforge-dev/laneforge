using Laneforge.Contracts.Features.Repositories.Endpoints.GetRepositories;

namespace Laneforge.Host.Features.Repositories.Endpoints.GetRepositories;

internal sealed class GetRepositoriesEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Repositories.Collection,
                async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new GetRepositoriesQuery(), cancellationToken)))
            .WithName("GetRepositories")
            .WithTags("Repositories")
            .Produces<IReadOnlyList<GetRepositoriesResponse>>()
            .ProducesStandardErrors();
    }
}
