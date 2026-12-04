using Laneforge.Contracts.Features.LiveSessions.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeWait;

internal sealed class ClaudeCodeWaitEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Hooks.ClaudeCodeWait,
                async Task<Results<ContentHttpResult, NoContent>> (
                    [FromBody] ClaudeHookInputContract input,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    await mediator.Send(new ClaudeCodeWaitCommand(input.SessionId ?? string.Empty), cancellationToken) is { } reason
                        ? TypedResults.Text(reason, "text/plain")
                        : TypedResults.NoContent())
            .Produces<string>(StatusCodes.Status200OK, "text/plain")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status410Gone)
            .WithName("ClaudeCodeWaitHook")
            .WithTags("Hooks")
            .ProducesStandardErrors();
    }
}
