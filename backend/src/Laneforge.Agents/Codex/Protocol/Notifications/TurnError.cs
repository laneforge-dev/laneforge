using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Notifications;

internal sealed record TurnError
{
    [JsonPropertyName("message")]
    public string? Message { get; init; }
}
