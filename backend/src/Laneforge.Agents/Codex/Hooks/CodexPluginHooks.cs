using Laneforge.Agents.Codex.Protocol.Daemon;
using Laneforge.Agents.Common.Plugins;

namespace Laneforge.Agents.Codex.Hooks;

internal static class CodexPluginHooks
{
    public const string StateKeyPath = "hooks.state";

    public static IReadOnlyList<CodexPluginHook> ReadLaneforgeHooks(HooksListResult? result)
    {
        var hooks = new List<CodexPluginHook>();
        if (result?.Data is not { } inventories)
        {
            return hooks;
        }

        foreach (var inventory in inventories)
        {
            if (inventory.Hooks is not { } entries)
            {
                continue;
            }

            foreach (var entry in entries)
            {
                if (entry is { PluginId: LaneforgePlugin.Id, Key: { } key, CurrentHash: { } hash, TrustStatus: { } trust })
                {
                    hooks.Add(new CodexPluginHook(key, hash, trust));
                }
            }
        }

        return hooks;
    }

    public static IReadOnlyList<ConfigEdit> TrustEdits(IReadOnlyList<CodexPluginHook> hooks)
    {
        Dictionary<string, ConfigHookTrust>? pending = null;
        foreach (var hook in hooks)
        {
            if (hook.NeedsTrust)
            {
                (pending ??= new Dictionary<string, ConfigHookTrust>(StringComparer.Ordinal))[hook.Key] = new ConfigHookTrust(hook.CurrentHash);
            }
        }

        return pending is null ? [] : [new ConfigEdit(StateKeyPath, pending, "upsert")];
    }

    public static IReadOnlyList<ConfigEdit> UntrustEdits(IReadOnlyList<CodexPluginHook> hooks)
    {
        var edits = new ConfigEdit[hooks.Count];
        for (var index = 0; index < hooks.Count; index++)
        {
            edits[index] = new ConfigEdit($"{StateKeyPath}.\"{EscapeKeyPath(hooks[index].Key)}\"", null, "replace");
        }

        return edits;
    }

    private static string EscapeKeyPath(string value) => value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
}
