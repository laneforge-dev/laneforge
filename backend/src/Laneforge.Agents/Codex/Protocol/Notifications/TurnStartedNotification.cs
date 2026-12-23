using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Notifications;

internal sealed record TurnStartedNotification
{
    [JsonPropertyName("turn")]
    public TurnRef? Turn { get; init; }
}
