namespace Laneforge.Host.Features.Events.Endpoints.GetEvents;

internal sealed class GetEventsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Events.Stream,
                ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                    TypedResults.ServerSentEvents(mediator.CreateStream(new GetEventsQuery(), cancellationToken)))
            .WithName("GetEvents")
            .WithTags("Events")
            .Produces(StatusCodes.Status200OK, contentType: "text/event-stream")
            .ProducesStandardErrors();
    }
}
