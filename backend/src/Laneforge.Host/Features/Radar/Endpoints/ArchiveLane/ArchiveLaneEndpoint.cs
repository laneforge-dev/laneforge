namespace Laneforge.Host.Features.Radar.Endpoints.ArchiveLane;

internal sealed class ArchiveLaneEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Repositories.LaneArchive,
                async ([FromRoute] Guid repositoryId, [FromRoute] string laneId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new ArchiveLaneCommand(repositoryId, Uri.UnescapeDataString(laneId)), cancellationToken)))
            .WithName("ArchiveLane")
            .WithTags("Radar")
            .Produces<LaneContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound);
    }
}
