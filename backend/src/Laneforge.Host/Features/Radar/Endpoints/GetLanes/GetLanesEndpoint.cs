namespace Laneforge.Host.Features.Radar.Endpoints.GetLanes;

internal sealed class GetLanesEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Repositories.Lanes,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new GetLanesQuery(repositoryId), cancellationToken)))
            .WithName("GetLanes")
            .WithTags("Radar")
            .Produces<IReadOnlyList<LaneContract>>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound);
    }
}
