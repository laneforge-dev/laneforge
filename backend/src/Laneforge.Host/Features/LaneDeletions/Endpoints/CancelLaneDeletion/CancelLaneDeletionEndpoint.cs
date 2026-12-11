namespace Laneforge.Host.Features.LaneDeletions.Endpoints.CancelLaneDeletion;

internal sealed class CancelLaneDeletionEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapDelete(
                ApiRoutes.Repositories.LaneDeletion,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new CancelLaneDeletionCommand(repositoryId, Uri.UnescapeDataString(laneId)), cancellationToken);
                    return TypedResults.NoContent();
                })
            .WithName("CancelLaneDeletion")
            .WithTags("LaneDeletion")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesStandardErrors(StatusCodes.Status404NotFound);
    }
}
