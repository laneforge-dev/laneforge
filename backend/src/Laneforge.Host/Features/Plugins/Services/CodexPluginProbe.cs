using System.Text.Json;
using Laneforge.Contracts.Features.Plugins.Models;
using Laneforge.Core.Agents.Codex;
using Laneforge.Core.Agents.Common;
using Laneforge.Host.Features.Plugins.Options;

namespace Laneforge.Host.Features.Plugins.Services;

[SingletonService(typeof(IPluginProbe))]
internal sealed class CodexPluginProbe(
    IAgentExecutableLocator executables,
    AgentCliRunner cli,
    CodexAppServerProbe appServer,
    IOptions<CodexOptions> codexOptions,
    IOptions<PluginStatusOptions> options) : IPluginProbe
{
    public AgentVendor Vendor => AgentVendor.Codex;

    public async Task<PluginStatusContract> ProbeAsync(CancellationToken cancellationToken)
    {
        if (executables.TryResolve("codex", codexOptions.Value.ExecutablePath) is not { } executable)
        {
            return PluginStatusContract.CliMissing;
        }

        var installed = await IsInstalledAsync(executable, cancellationToken);
        if (installed is not true)
        {
            return installed is null ? PluginStatusContract.CheckFailed : PluginStatusContract.NotInstalled;
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var response = await appServer.RequestAsync(executable, id => CodexMessages.HooksList(id, home), cancellationToken);
        if (response is not { Error: null })
        {
            return PluginStatusContract.CheckFailed;
        }

        return CodexPluginHooks.ReadLaneforgeHooks(response.Result).Any(hook => hook.NeedsTrust)
            ? PluginStatusContract.HooksUntrusted
            : PluginStatusContract.Installed;
    }

    private async Task<bool?> IsInstalledAsync(string executable, CancellationToken cancellationToken)
    {
        var output = await cli.RunAsync(
            executable,
            ["plugin", "list", "--json", "--marketplace", LaneforgePlugin.Marketplace],
            options.Value.Timeout,
            cancellationToken);
        if (output is null)
        {
            return null;
        }

        try
        {
            using var list = JsonDocument.Parse(output);
            if (list.RootElement.ValueKind != JsonValueKind.Object
                || !list.RootElement.TryGetProperty("installed", out var installed)
                || installed.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            return installed.EnumerateArray().Any(plugin =>
                plugin.ValueKind == JsonValueKind.Object
                && plugin.TryGetProperty("pluginId", out var id) && id.ValueKind == JsonValueKind.String && id.GetString() == LaneforgePlugin.Id
                && plugin.TryGetProperty("enabled", out var enabled) && enabled.ValueKind == JsonValueKind.True);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
