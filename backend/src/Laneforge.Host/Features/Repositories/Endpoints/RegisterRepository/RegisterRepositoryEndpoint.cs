using Laneforge.Contracts.Features.Repositories.Endpoints.RegisterRepository;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Laneforge.Host.Features.Repositories.Endpoints.RegisterRepository;

internal sealed class RegisterRepositoryEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Repositories.Collection,
                async Task<Results<Created<RegisterRepositoryResponse>, Ok<RegisterRepositoryResponse>>> (
                    [FromBody] RegisterRepositoryRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                {
                    var result = await mediator.Send(
                        new RegisterRepositoryCommand(request.Path, request.BaseBranch),
                        cancellationToken);

                    return result.Added
                        ? TypedResults.Created(
                            ApiRoutes.Repositories.ById.Replace("{repositoryId}", result.Repository.Id.ToString()),
                            result.Repository)
                        : TypedResults.Ok(result.Repository);
                })
            .WithName("RegisterRepository")
            .WithTags("Repositories")
            .ProducesStandardErrors();
    }
}
