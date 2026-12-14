using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Launcher;

internal sealed record ClaudeSessionFileJson
{
    [JsonPropertyName("session_id")]
    public string? SessionId { get; init; }

    [JsonPropertyName("cwd")]
    public string? Cwd { get; init; }
}
