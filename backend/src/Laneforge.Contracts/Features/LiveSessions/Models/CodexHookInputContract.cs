using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Features.LiveSessions.Models;

public sealed record CodexHookInputContract(
    [property: JsonPropertyName("session_id")] string? SessionId,
    [property: JsonPropertyName("turn_id")] string? TurnId,
    [property: JsonPropertyName("cwd")] string? Cwd,
    [property: JsonPropertyName("stop_hook_active")] bool? StopHookActive);
