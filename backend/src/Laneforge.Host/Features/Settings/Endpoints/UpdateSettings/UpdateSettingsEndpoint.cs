using Laneforge.Contracts.Features.Settings.Endpoints.UpdateSettings;
using Laneforge.Contracts.Features.Settings.Models;

namespace Laneforge.Host.Features.Settings.Endpoints.UpdateSettings;

internal sealed class UpdateSettingsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPut(
                ApiRoutes.Settings.Root,
                async (
                    [FromBody] UpdateSettingsRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new UpdateSettingsCommand(
                            request.DefaultMode,
                            request.ClaudePath,
                            request.CodexPath,
                            request.PreferredVendor,
                            request.ConciseResponses,
                            request.CompactCommandOutput,
                            request.Editor,
                            request.DiscoverSessions),
                        cancellationToken)))
            .WithName("UpdateSettings")
            .WithTags("Settings")
            .Produces<SettingsContract>()
            .ProducesStandardErrors();
    }
}
