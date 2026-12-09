using Laneforge.Contracts.Features.Plugins.Endpoints.GetPlugins;
using Laneforge.Host.Features.Plugins.Services;

namespace Laneforge.Host.Features.Plugins.Endpoints.RecheckPlugins;

internal sealed class RecheckPluginsCommandHandler(PluginStatusService plugins)
    : ICommandHandler<RecheckPluginsCommand, GetPluginsResponse>
{
    public async ValueTask<GetPluginsResponse> Handle(RecheckPluginsCommand command, CancellationToken cancellationToken) =>
        await plugins.CheckAsync(cancellationToken);
}
