namespace Laneforge.Agents.Codex;

internal static class CodexModes
{
    private static readonly CodexSandbox ReadOnly = new("read-only", "never");
    private static readonly CodexSandbox WorkspaceUntrusted = new("workspace-write", "untrusted");

    public static CodexSandbox ToSandbox(string mode) => mode switch
    {
        AgentModes.Plan => ReadOnly,
        AgentModes.AcceptEdits or AgentModes.Default => WorkspaceUntrusted,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown agent mode.")
    };
}
