using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Hooks;

internal sealed record CodexHookPayloadJson
{
    [JsonPropertyName("session_id")]
    public string? SessionId { get; init; }

    [JsonPropertyName("turn_id")]
    public string? TurnId { get; init; }

    [JsonPropertyName("cwd")]
    public string? Cwd { get; init; }

    [JsonPropertyName("stop_hook_active")]
    public bool? StopHookActive { get; init; }
}
