namespace Laneforge.Agents.Codex.Hooks;

internal static class CodexHookKinds
{
    public static readonly HookSpec Unsupported = new(false, TimeSpan.Zero, false, false);
    private static readonly HookSpec SessionStart = new(true, TimeSpan.FromSeconds(5), false, false);
    private static readonly HookSpec Stop = new(true, TimeSpan.FromSeconds(5), false, false);
    private static readonly HookSpec SessionEnd = new(true, TimeSpan.FromSeconds(2), false, false);
    private static readonly HookSpec ShareFile = new(true, TimeSpan.FromSeconds(30), false, false);

    public static HookSpec Spec(AgentHookKind kind) => kind switch
    {
        AgentHookKind.SessionStart => SessionStart,
        AgentHookKind.Stop => Stop,
        AgentHookKind.SessionEnd => SessionEnd,
        AgentHookKind.ShareFile => ShareFile,
        _ => Unsupported
    };
}
