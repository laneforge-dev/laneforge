using Laneforge.Core.Agents.Common;

namespace Laneforge.Core.Store.Sqlite;

internal static class StoreEnumText
{
    public static string From(AgentSessionKind value) => value switch
    {
        AgentSessionKind.Managed => "managed",
        AgentSessionKind.Observed => "observed",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null)
    };

    public static string From(AgentVendor value) => value switch
    {
        AgentVendor.ClaudeCode => AgentVendorCatalog.ClaudeCodeStoredName,
        AgentVendor.Codex => AgentVendorCatalog.CodexStoredName,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null)
    };

    public static string From(AgentSessionStatus value) => value switch
    {
        AgentSessionStatus.Starting => "starting",
        AgentSessionStatus.Running => "running",
        AgentSessionStatus.Idle => "idle",
        AgentSessionStatus.Stopped => "stopped",
        AgentSessionStatus.Failed => "failed",
        AgentSessionStatus.Resumable => "resumable",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null)
    };

    public static string From(LiveMessageState value) => value switch
    {
        LiveMessageState.Queued => "queued",
        LiveMessageState.Delivered => "delivered",
        LiveMessageState.Dropped => "dropped",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null)
    };

    public static LiveMessageState ToLiveMessageState(string value) => value switch
    {
        "queued" => LiveMessageState.Queued,
        "delivered" => LiveMessageState.Delivered,
        "dropped" => LiveMessageState.Dropped,
        _ => throw new InvalidDataException($"Unknown live message state '{value}'.")
    };

    public static AgentSessionKind ToKind(string value) => value switch
    {
        "managed" => AgentSessionKind.Managed,
        "observed" => AgentSessionKind.Observed,
        _ => throw new InvalidDataException($"Unknown agent session kind '{value}'.")
    };

    public static AgentVendor ToVendor(string value) => value switch
    {
        AgentVendorCatalog.ClaudeCodeStoredName => AgentVendor.ClaudeCode,
        AgentVendorCatalog.CodexStoredName => AgentVendor.Codex,
        _ => throw new InvalidDataException($"Unknown agent vendor '{value}'.")
    };

    public static AgentSessionStatus ToStatus(string value) => value switch
    {
        "starting" => AgentSessionStatus.Starting,
        "running" => AgentSessionStatus.Running,
        "idle" => AgentSessionStatus.Idle,
        "stopped" => AgentSessionStatus.Stopped,
        "failed" => AgentSessionStatus.Failed,
        "resumable" => AgentSessionStatus.Resumable,
        _ => throw new InvalidDataException($"Unknown agent session status '{value}'.")
    };
}
