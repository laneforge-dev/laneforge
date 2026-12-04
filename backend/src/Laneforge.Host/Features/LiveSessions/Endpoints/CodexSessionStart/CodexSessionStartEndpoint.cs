using Laneforge.Contracts.Features.LiveSessions.Models;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.CodexSessionStart;

internal sealed class CodexSessionStartEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Hooks.CodexSessionStart,
                async (
                    [FromBody] CodexHookInputContract input,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new CodexSessionStartCommand(input.SessionId ?? string.Empty), cancellationToken);
                    return TypedResults.NoContent();
                })
            .Produces(StatusCodes.Status204NoContent)
            .WithName("CodexSessionStartHook")
            .WithTags("Hooks")
            .ProducesStandardErrors();
    }
}
