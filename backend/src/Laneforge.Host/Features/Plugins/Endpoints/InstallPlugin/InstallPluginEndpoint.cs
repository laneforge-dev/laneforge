using Laneforge.Contracts.Features.Plugins.Endpoints.GetPlugins;
using Laneforge.Contracts.Features.Plugins.Endpoints.InstallPlugin;
using Laneforge.Host.Features.Agents.Extensions;

namespace Laneforge.Host.Features.Plugins.Endpoints.InstallPlugin;

internal sealed class InstallPluginEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Plugins.Install,
                async (
                    [FromBody] InstallPluginRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new InstallPluginCommand(request.Vendor.ToVendor()), cancellationToken)))
            .WithName("InstallPlugin")
            .WithTags("Plugins")
            .Produces<GetPluginsResponse>()
            .ProducesStandardErrors(StatusCodes.Status502BadGateway);
    }
}
