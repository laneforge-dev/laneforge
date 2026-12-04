using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Features.LiveSessions.Models;

public sealed record ClaudeHookInputContract(
    [property: JsonPropertyName("session_id")] string? SessionId,
    [property: JsonPropertyName("cwd")] string? Cwd);
