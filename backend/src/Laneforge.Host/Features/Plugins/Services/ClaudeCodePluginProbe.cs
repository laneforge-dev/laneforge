using System.Text.Json;
using Laneforge.Contracts.Features.Plugins.Models;
using Laneforge.Core.Agents.ClaudeCode;
using Laneforge.Core.Agents.Common;
using Laneforge.Host.Features.Plugins.Options;

namespace Laneforge.Host.Features.Plugins.Services;

[SingletonService(typeof(IPluginProbe))]
internal sealed class ClaudeCodePluginProbe(
    IAgentExecutableLocator executables,
    AgentCliRunner cli,
    IOptions<ClaudeCodeOptions> claudeOptions,
    IOptions<PluginStatusOptions> options) : IPluginProbe
{
    public AgentVendor Vendor => AgentVendor.ClaudeCode;

    public async Task<PluginStatusContract> ProbeAsync(CancellationToken cancellationToken)
    {
        if (executables.TryResolve("claude", claudeOptions.Value.ExecutablePath) is not { } executable)
        {
            return PluginStatusContract.CliMissing;
        }

        if (await cli.RunAsync(executable, ["plugin", "list", "--json"], options.Value.Timeout, cancellationToken) is not { } output)
        {
            return PluginStatusContract.CheckFailed;
        }

        try
        {
            using var list = JsonDocument.Parse(output);
            if (list.RootElement.ValueKind != JsonValueKind.Array)
            {
                return PluginStatusContract.CheckFailed;
            }

            return list.RootElement.EnumerateArray().Any(IsLaneforgeUserPlugin)
                ? PluginStatusContract.Installed
                : PluginStatusContract.NotInstalled;
        }
        catch (JsonException)
        {
            return PluginStatusContract.CheckFailed;
        }
    }

    private static bool IsLaneforgeUserPlugin(JsonElement plugin) =>
        plugin.ValueKind == JsonValueKind.Object
        && plugin.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String && id.GetString() == LaneforgePlugin.Id
        && plugin.TryGetProperty("scope", out var scope) && scope.ValueKind == JsonValueKind.String && scope.GetString() == "user"
        && plugin.TryGetProperty("enabled", out var enabled) && enabled.ValueKind == JsonValueKind.True;
}
