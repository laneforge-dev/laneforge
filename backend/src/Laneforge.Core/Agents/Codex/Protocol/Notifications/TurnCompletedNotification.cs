using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Notifications;

internal sealed record TurnCompletedNotification
{
    [JsonPropertyName("turn")]
    public TurnRef? Turn { get; init; }
}
