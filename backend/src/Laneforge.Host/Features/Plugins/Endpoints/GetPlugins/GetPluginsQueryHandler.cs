using Laneforge.Contracts.Features.Plugins.Endpoints.GetPlugins;
using Laneforge.Host.Features.Plugins.Services;

namespace Laneforge.Host.Features.Plugins.Endpoints.GetPlugins;

internal sealed class GetPluginsQueryHandler(PluginStatusService plugins) : IQueryHandler<GetPluginsQuery, GetPluginsResponse>
{
    public ValueTask<GetPluginsResponse> Handle(GetPluginsQuery query, CancellationToken cancellationToken) =>
        ValueTask.FromResult(plugins.Get());
}
