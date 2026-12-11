using Laneforge.Contracts.Features.Repositories.Endpoints.DiscoverRepositories;

namespace Laneforge.Host.Features.Repositories.Endpoints.DiscoverRepositories;

internal sealed class DiscoverRepositoriesEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Repositories.Discover,
                async (
                    [FromQuery] string? path,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new DiscoverRepositoriesQuery(path ?? string.Empty), cancellationToken)))
            .WithName("DiscoverRepositories")
            .WithTags("Repositories")
            .Produces<DiscoverRepositoriesResponse>()
            .ProducesStandardErrors();
    }
}
