namespace Laneforge.Core.Agents.Codex;

internal sealed record CodexHookEdit(string KeyPath, string MergeStrategy, IReadOnlyList<CodexPluginHook>? Hooks);
