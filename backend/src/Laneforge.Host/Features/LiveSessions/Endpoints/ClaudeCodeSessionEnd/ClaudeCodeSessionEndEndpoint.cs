using Laneforge.Contracts.Features.LiveSessions.Models;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeSessionEnd;

internal sealed class ClaudeCodeSessionEndEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Hooks.ClaudeCodeSessionEnd,
                async (
                    [FromBody] ClaudeHookInputContract input,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    {
                    await mediator.Send(new ClaudeCodeSessionEndCommand(input.SessionId ?? string.Empty), cancellationToken);
                    return TypedResults.NoContent();
                })
            .Produces(StatusCodes.Status204NoContent)
            .WithName("ClaudeCodeSessionEndHook")
            .WithTags("Hooks")
            .ProducesStandardErrors();
    }
}
