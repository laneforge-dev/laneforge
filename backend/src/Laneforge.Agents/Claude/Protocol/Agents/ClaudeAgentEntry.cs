using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Agents;

internal sealed record ClaudeAgentEntry
{
    [JsonPropertyName("sessionId")]
    public string? SessionId { get; init; }

    [JsonPropertyName("pid")]
    public int? Pid { get; init; }

    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("kind")]
    public string? Kind { get; init; }
}
