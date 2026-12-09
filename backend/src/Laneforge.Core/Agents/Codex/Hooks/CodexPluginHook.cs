namespace Laneforge.Core.Agents.Codex;

internal sealed record CodexPluginHook(string Key, string CurrentHash, string TrustStatus)
{
    public bool NeedsTrust => TrustStatus is "untrusted" or "modified";
}
