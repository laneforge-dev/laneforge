using System.Text.Json;
using Laneforge.Core.Agents.Common;

namespace Laneforge.Core.Agents.Codex;

internal static class CodexPluginHooks
{
    public static IReadOnlyList<CodexPluginHook> ReadLaneforgeHooks(JsonElement hooksListResult)
    {
        List<CodexPluginHook> hooks = [];
        if (hooksListResult.ValueKind != JsonValueKind.Object
            || !hooksListResult.TryGetProperty("data", out var data)
            || data.ValueKind != JsonValueKind.Array)
        {
            return hooks;
        }

        foreach (var inventory in data.EnumerateArray())
        {
            if (!inventory.TryGetProperty("hooks", out var entries) || entries.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var entry in entries.EnumerateArray())
            {
                if (!entry.TryGetProperty("pluginId", out var pluginId) || pluginId.GetString() != LaneforgePlugin.Id)
                {
                    continue;
                }

                hooks.Add(new CodexPluginHook(
                    entry.GetProperty("key").GetString()!,
                    entry.GetProperty("currentHash").GetString()!,
                    entry.GetProperty("trustStatus").GetString()!));
            }
        }

        return hooks;
    }
}
