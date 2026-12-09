using Laneforge.Contracts.Features.LiveSessions.Models;
using Laneforge.Host.Features.Share;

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
                    return TypedResults.Ok(ShareFileTool.SessionStartOutput);
                })
            .Produces<HookOutputContract>()
            .WithName("CodexSessionStartHook")
            .WithTags("Hooks")
            .ProducesStandardErrors();
    }
}
