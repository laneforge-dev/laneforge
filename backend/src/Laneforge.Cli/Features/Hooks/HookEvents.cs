using Laneforge.Contracts.Common;

namespace Laneforge.Cli.Features.Hooks;

internal static class HookEvents
{
    public const string SessionStart = "session-start";
    public const string Wait = "wait";
    public const string PendingInput = "pending-input";
    public const string QuickMode = "quick";

    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(5);

    private static readonly Dictionary<string, (string Route, TimeSpan Timeout)> Claude = new(StringComparer.Ordinal)
    {
        [SessionStart] = (ApiRoutes.Hooks.ClaudeCodeSessionStart, DefaultTimeout),
        ["stop"] = (ApiRoutes.Hooks.ClaudeCodeStop, DefaultTimeout),
        ["session-end"] = (ApiRoutes.Hooks.ClaudeCodeSessionEnd, DefaultTimeout),
        ["pre-tool-use"] = (ApiRoutes.Hooks.ClaudeCodePreToolUse, DefaultTimeout),
        [PendingInput] = (ApiRoutes.Hooks.ClaudeCodePendingInput, TimeSpan.FromSeconds(575)),
        [Wait] = (ApiRoutes.Hooks.ClaudeCodeWait, TimeSpan.FromSeconds(70))
    };

    private static readonly Dictionary<string, (string Route, TimeSpan Timeout)> Codex = new(StringComparer.Ordinal)
    {
        [SessionStart] = (ApiRoutes.Hooks.CodexSessionStart, DefaultTimeout),
        ["stop"] = (ApiRoutes.Hooks.CodexStop, DefaultTimeout),
        ["session-end"] = (ApiRoutes.Hooks.CodexSessionEnd, TimeSpan.FromSeconds(2))
    };

    private static readonly TimeSpan QuickTimeout = TimeSpan.FromSeconds(4);

    public static bool TryGetClaude(string hookEvent, string mode, out (string Route, TimeSpan Timeout) target)
    {
        if (!Claude.TryGetValue(hookEvent, out target))
        {
            return false;
        }

        if (hookEvent == PendingInput && mode == QuickMode)
        {
            target = target with { Timeout = QuickTimeout };
        }

        return true;
    }

    public static bool TryGetCodex(string hookEvent, out (string Route, TimeSpan Timeout) target) =>
        Codex.TryGetValue(hookEvent, out target);
}
