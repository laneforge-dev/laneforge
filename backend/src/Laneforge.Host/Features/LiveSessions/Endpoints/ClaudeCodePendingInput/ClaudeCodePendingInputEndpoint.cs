using Laneforge.Contracts.Features.LiveSessions.Models;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodePendingInput;

internal sealed class ClaudeCodePendingInputEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Hooks.ClaudeCodePendingInput,
                async (
                    [FromBody] ClaudePendingInputHookContract input,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    await mediator.Send(new ClaudeCodePendingInputCommand(input), cancellationToken) is { } output
                        ? Results.Text(output, "application/json")
                        : Results.NoContent())
            .WithName("ClaudeCodePendingInputHook")
            .WithTags("Hooks")
            .Produces(StatusCodes.Status200OK, contentType: "application/json")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesStandardErrors();
    }
}
