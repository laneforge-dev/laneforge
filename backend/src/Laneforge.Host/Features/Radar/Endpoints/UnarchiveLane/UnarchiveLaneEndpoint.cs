namespace Laneforge.Host.Features.Radar.Endpoints.UnarchiveLane;

internal sealed class UnarchiveLaneEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Repositories.LaneUnarchive,
                async ([FromRoute] Guid repositoryId, [FromRoute] string laneId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new UnarchiveLaneCommand(repositoryId, Uri.UnescapeDataString(laneId)), cancellationToken)))
            .WithName("UnarchiveLane")
            .WithTags("Radar")
            .Produces<LaneContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound);
    }
}
