using Laneforge.Contracts.Features.Plugins.Endpoints.GetPlugins;
using Laneforge.Host.Features.Plugins.Services;

namespace Laneforge.Host.Features.Plugins.Endpoints.RemovePlugin;

internal sealed class RemovePluginCommandHandler(PluginStatusService plugins)
    : ICommandHandler<RemovePluginCommand, GetPluginsResponse>
{
    public async ValueTask<GetPluginsResponse> Handle(RemovePluginCommand command, CancellationToken cancellationToken) =>
        await plugins.RemoveAsync(command.Vendor, cancellationToken);
}
