using Laneforge.Contracts.Features.LiveSessions.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.CodexStop;

internal sealed class CodexStopEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Hooks.CodexStop,
                async Task<Results<Ok<CodexStopHookOutputContract>, NoContent>> (
                    [FromBody] CodexHookInputContract input,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    await mediator.Send(new CodexStopCommand(input.SessionId ?? string.Empty), cancellationToken) is { } reason
                        ? TypedResults.Ok(new CodexStopHookOutputContract("block", reason))
                        : TypedResults.NoContent())
            .Produces<CodexStopHookOutputContract>()
            .Produces(StatusCodes.Status204NoContent)
            .WithName("CodexStopHook")
            .WithTags("Hooks")
            .ProducesStandardErrors();
    }
}
