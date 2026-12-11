using Laneforge.Contracts.Features.Repositories.Endpoints.InitializeRepository;
using Laneforge.Contracts.Features.Repositories.Endpoints.RegisterRepository;

namespace Laneforge.Host.Features.Repositories.Endpoints.InitializeRepository;

internal sealed class InitializeRepositoryEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Repositories.Initialize,
                async (
                    [FromBody] InitializeRepositoryRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                {
                    var result = await mediator.Send(new InitializeRepositoryCommand(request.Path ?? string.Empty), cancellationToken);
                    return TypedResults.Created(
                        ApiRoutes.Repositories.ById.Replace("{repositoryId}", result.Repository.Id.ToString()),
                        result.Repository);
                })
            .WithName("InitializeRepository")
            .WithTags("Repositories")
            .Produces<RegisterRepositoryResponse>(StatusCodes.Status201Created)
            .ProducesStandardErrors(StatusCodes.Status409Conflict);
    }
}
