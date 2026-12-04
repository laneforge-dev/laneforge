namespace Laneforge.Host.Features.Radar.Endpoints.RemoveLane;

internal sealed class RemoveLaneEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapDelete(
                ApiRoutes.Repositories.LaneById,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromQuery] bool? deleteFromDisk,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                {
                    await mediator.Send(
                        new RemoveLaneCommand(repositoryId, Uri.UnescapeDataString(laneId), deleteFromDisk ?? false),
                        cancellationToken);
                    return TypedResults.NoContent();
                })
            .WithName("RemoveLane")
            .WithTags("Radar")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
