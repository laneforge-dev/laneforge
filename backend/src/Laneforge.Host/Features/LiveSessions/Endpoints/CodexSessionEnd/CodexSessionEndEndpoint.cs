using Laneforge.Contracts.Features.LiveSessions.Models;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.CodexSessionEnd;

internal sealed class CodexSessionEndEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Hooks.CodexSessionEnd,
                async (
                    [FromBody] CodexHookInputContract input,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new CodexSessionEndCommand(input.SessionId ?? string.Empty), cancellationToken);
                    return TypedResults.NoContent();
                })
            .Produces(StatusCodes.Status204NoContent)
            .WithName("CodexSessionEndHook")
            .WithTags("Hooks")
            .ProducesStandardErrors();
    }
}
