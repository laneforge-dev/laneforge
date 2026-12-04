using Laneforge.Contracts.Features.Settings.Models;

namespace Laneforge.Host.Features.Settings.Endpoints.GetSettings;

internal sealed class GetSettingsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Settings.Root,
                async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new GetSettingsQuery(), cancellationToken)))
            .WithName("GetSettings")
            .WithTags("Settings")
            .Produces<SettingsContract>()
            .ProducesStandardErrors();
    }
}
