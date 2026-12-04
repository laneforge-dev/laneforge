namespace Laneforge.Host.Features.Radar.Endpoints.GetRadar;

internal sealed class GetRadarEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Repositories.Radar,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new GetRadarQuery(repositoryId), cancellationToken)))
            .WithName("GetRadar")
            .WithTags("Radar")
            .Produces<RadarSnapshotContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound);
    }
}
