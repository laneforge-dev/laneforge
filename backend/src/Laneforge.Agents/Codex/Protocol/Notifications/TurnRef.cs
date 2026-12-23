using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Notifications;

internal sealed record TurnRef
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("error")]
    public TurnError? Error { get; init; }
}
