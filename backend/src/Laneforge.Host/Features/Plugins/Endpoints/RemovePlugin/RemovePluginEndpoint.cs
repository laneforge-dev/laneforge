using Laneforge.Contracts.Features.Plugins.Endpoints.GetPlugins;
using Laneforge.Contracts.Features.Plugins.Endpoints.RemovePlugin;
using Laneforge.Host.Features.Agents.Extensions;

namespace Laneforge.Host.Features.Plugins.Endpoints.RemovePlugin;

internal sealed class RemovePluginEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Plugins.Remove,
                async (
                    [FromBody] RemovePluginRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new RemovePluginCommand(request.Vendor.ToVendor()), cancellationToken)))
            .WithName("RemovePlugin")
            .WithTags("Plugins")
            .Produces<GetPluginsResponse>()
            .ProducesStandardErrors(StatusCodes.Status502BadGateway);
    }
}
