using Laneforge.Contracts.Features.LiveSessions.Models;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeLauncher;

internal sealed class ClaudeCodeLauncherEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Hooks.ClaudeCodeLauncher,
                async (
                    [FromBody] ClaudeLauncherContract input,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    Results.Text(await mediator.Send(new ClaudeCodeLauncherCommand(input), cancellationToken)))
            .WithName("ClaudeCodeLauncher")
            .WithTags("Hooks")
            .Produces(StatusCodes.Status200OK)
            .ProducesStandardErrors();
    }
}
