namespace Laneforge.Agents.Claude.Hooks;

internal static class ClaudeHookKinds
{
    public static readonly HookSpec Unsupported = new(false, TimeSpan.Zero, false, false);

    private static readonly HookSpec SessionStart = new(true, TimeSpan.FromSeconds(5), false, true);
    private static readonly HookSpec SessionEnd = new(true, TimeSpan.FromSeconds(5), false, false);
    private static readonly HookSpec Stop = new(true, TimeSpan.FromSeconds(5), false, false);
    private static readonly HookSpec Wait = new(true, TimeSpan.FromSeconds(70), true, false);
    private static readonly HookSpec PermissionRequest = new(true, TimeSpan.FromSeconds(575), false, false);
    private static readonly HookSpec Activity = new(true, TimeSpan.FromSeconds(4), false, false);
    private static readonly HookSpec ShareFile = new(true, TimeSpan.FromSeconds(30), false, false);

    public static HookSpec Spec(AgentHookKind kind) => kind switch
    {
        AgentHookKind.SessionStart => SessionStart,
        AgentHookKind.SessionEnd => SessionEnd,
        AgentHookKind.Stop => Stop,
        AgentHookKind.Wait => Wait,
        AgentHookKind.PermissionRequest => PermissionRequest,
        AgentHookKind.Activity => Activity,
        AgentHookKind.ShareFile => ShareFile,
        _ => Unsupported
    };
}
