using Laneforge.Contracts.Features.LiveSessions.Models;
using Laneforge.Host.Features.Share;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeSessionStart;

internal sealed class ClaudeCodeSessionStartEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Hooks.ClaudeCodeSessionStart,
                async (
                    [FromBody] ClaudeHookInputContract input,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    {
                    await mediator.Send(new ClaudeCodeSessionStartCommand(input.SessionId ?? string.Empty), cancellationToken);
                    return TypedResults.Ok(ShareFileTool.SessionStartOutput);
                })
            .Produces<HookOutputContract>()
            .WithName("ClaudeCodeSessionStartHook")
            .WithTags("Hooks")
            .ProducesStandardErrors();
    }
}
