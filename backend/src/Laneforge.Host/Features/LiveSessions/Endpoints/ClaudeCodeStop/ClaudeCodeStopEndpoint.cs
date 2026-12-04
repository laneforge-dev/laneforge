using Laneforge.Contracts.Features.LiveSessions.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeStop;

internal sealed class ClaudeCodeStopEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Hooks.ClaudeCodeStop,
                async Task<Results<Ok<ClaudeStopHookOutputContract>, NoContent>> (
                    [FromBody] ClaudeHookInputContract input,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    await mediator.Send(new ClaudeCodeStopCommand(input.SessionId ?? string.Empty), cancellationToken) is { } reason
                        ? TypedResults.Ok(new ClaudeStopHookOutputContract("block", reason))
                        : TypedResults.NoContent())
            .Produces<ClaudeStopHookOutputContract>()
            .Produces(StatusCodes.Status204NoContent)
            .WithName("ClaudeCodeStopHook")
            .WithTags("Hooks")
            .ProducesStandardErrors();
    }
}
