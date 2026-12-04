namespace Laneforge.Core.Agents.Codex;

internal static class CodexModes
{
    public static (string Sandbox, string ApprovalPolicy) Map(string mode) => mode switch
    {
        AgentModes.Plan => ("read-only", "never"),
        AgentModes.AcceptEdits or AgentModes.Default => ("workspace-write", "on-request"),
        _ => ("workspace-write", "never")
    };
}
