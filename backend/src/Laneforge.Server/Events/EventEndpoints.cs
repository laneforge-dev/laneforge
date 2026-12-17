using Laneforge.App.Abstraction.Events;
using Laneforge.Server.Endpoints;
using Laneforge.Server.Security;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Events;

internal static class EventEndpoints
{
    public static IEndpointRouteBuilder MapEventEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.Events.Stream, static (
                HttpRequest request,
                [FromServices] IClientEventStream stream,
                [FromServices] IOptions<ClientEventStreamOptions> options,
                [FromServices] TimeProvider time) =>
                new ClientEventStreamResult(stream, LastEventId(request), options.Value.Heartbeat, time))
            .WithName("GetEvents")
            .WithTags("Events")
            .Produces(StatusCodes.Status200OK, contentType: "text/event-stream")
            .ProducesStandardErrors()
            .RequireClient(ClientKind.Ui);
        return app;
    }

    private static string? LastEventId(HttpRequest request) =>
        request.Headers["Last-Event-ID"] is { Count: > 0 } header ? header.ToString() : null;
}
