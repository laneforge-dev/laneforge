using Laneforge.Contracts.Features.LiveSessions.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Laneforge.Host.Features.Share.Endpoints.ClaudeCodePreToolUse;

internal sealed class ClaudeCodePreToolUseEndpoint : IEndpoint
{
    private static readonly HookOutputContract Allow =
        new(new HookSpecificOutputContract("PreToolUse", PermissionDecision: "allow"));

    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Hooks.ClaudeCodePreToolUse,
                async Task<Results<Ok<HookOutputContract>, NoContent>> (
                    [FromBody] ClaudePreToolUseHookInputContract input,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    await mediator.Send(
                        new ClaudeCodePreToolUseCommand(input.SessionId, input.ToolName, input.ToolUseId),
                        cancellationToken)
                        ? TypedResults.Ok(Allow)
                        : TypedResults.NoContent())
            .Produces<HookOutputContract>()
            .Produces(StatusCodes.Status204NoContent)
            .WithName("ClaudeCodePreToolUseHook")
            .WithTags("Hooks")
            .ProducesStandardErrors();
    }
}
