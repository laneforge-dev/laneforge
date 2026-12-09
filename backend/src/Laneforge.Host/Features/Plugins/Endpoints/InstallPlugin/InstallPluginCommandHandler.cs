using Laneforge.Contracts.Features.Plugins.Endpoints.GetPlugins;
using Laneforge.Host.Features.Plugins.Services;

namespace Laneforge.Host.Features.Plugins.Endpoints.InstallPlugin;

internal sealed class InstallPluginCommandHandler(PluginStatusService plugins)
    : ICommandHandler<InstallPluginCommand, GetPluginsResponse>
{
    public async ValueTask<GetPluginsResponse> Handle(InstallPluginCommand command, CancellationToken cancellationToken) =>
        await plugins.InstallAsync(command.Vendor, cancellationToken);
}
