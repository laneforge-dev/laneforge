namespace Laneforge.Host.Features.Repositories.Endpoints.RemoveRepository;

internal sealed class RemoveRepositoryEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapDelete(
                ApiRoutes.Repositories.ById,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new RemoveRepositoryCommand(repositoryId), cancellationToken);
                    return TypedResults.NoContent();
                })
            .WithName("RemoveRepository")
            .WithTags("Repositories")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesStandardErrors(StatusCodes.Status404NotFound);
    }
}
