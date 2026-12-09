using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Contracts.Features.Plugins.Endpoints.GetPlugins;
using Laneforge.Contracts.Features.Plugins.Models;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Events.Services;

namespace Laneforge.Host.Features.Plugins.Services;

[SingletonService]
internal sealed class PluginStatusService
{
    private readonly IReadOnlyList<IPluginProbe> _probes;
    private readonly IReadOnlyList<IPluginInstaller> _installers;
    private readonly ServerEventBroadcaster _broadcaster;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly SemaphoreSlim _installGate = new(1, 1);
    private volatile IReadOnlyList<PluginStateContract> _states;

    public PluginStatusService(
        IEnumerable<IPluginProbe> probes,
        IEnumerable<IPluginInstaller> installers,
        ServerEventBroadcaster broadcaster)
    {
        _probes = [.. probes.OrderBy(probe => probe.Vendor)];
        _installers = [.. installers];
        _broadcaster = broadcaster;
        _states = WithStatus(PluginStatusContract.Checking);
    }

    public GetPluginsResponse Get() => new(_states);

    public async Task<GetPluginsResponse> CheckAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            Publish(WithStatus(PluginStatusContract.Checking));
            var results = await Task.WhenAll(_probes.Select(async probe =>
                new PluginStateContract(probe.Vendor.ToContract(), await probe.ProbeAsync(cancellationToken))));
            Publish(results);
            return Get();
        }
        finally
        {
            _gate.Release();
        }
    }

    public Task<GetPluginsResponse> InstallAsync(AgentVendor vendor, CancellationToken cancellationToken) =>
        ChangeAsync(vendor, (installer, token) => installer.InstallAsync(token), cancellationToken);

    public Task<GetPluginsResponse> RemoveAsync(AgentVendor vendor, CancellationToken cancellationToken) =>
        ChangeAsync(vendor, (installer, token) => installer.RemoveAsync(token), cancellationToken);

    private async Task<GetPluginsResponse> ChangeAsync(
        AgentVendor vendor,
        Func<IPluginInstaller, CancellationToken, Task> change,
        CancellationToken cancellationToken)
    {
        var installer = _installers.First(candidate => candidate.Vendor == vendor);
        await _installGate.WaitAsync(cancellationToken);
        try
        {
            await change(installer, cancellationToken);
        }
        finally
        {
            _installGate.Release();
            await CheckAsync(CancellationToken.None);
        }

        return Get();
    }

    private IReadOnlyList<PluginStateContract> WithStatus(PluginStatusContract status) =>
        [.. _probes.Select(probe => new PluginStateContract(probe.Vendor.ToContract(), status))];

    private void Publish(IReadOnlyList<PluginStateContract> states)
    {
        _states = states;
        _broadcaster.Publish(
            ServerEventTypes.PluginsUpdated,
            JsonSerializer.Serialize(Get(), LaneforgeJsonContext.Default.GetPluginsResponse));
    }
}
