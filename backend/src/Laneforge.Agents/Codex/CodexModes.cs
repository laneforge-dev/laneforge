namespace Laneforge.Agents.Codex;

internal static class CodexModes
{
    private static readonly CodexSandbox ReadOnly = new("read-only", "never");
    private static readonly CodexSandbox WorkspaceOnRequest = new("workspace-write", "on-request");

    public static CodexSandbox ToSandbox(string mode) => mode switch
    {
        AgentModes.Plan => ReadOnly,
        AgentModes.AcceptEdits or AgentModes.Default => WorkspaceOnRequest,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown agent mode.")
    };
}
