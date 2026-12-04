using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Notifications;

internal sealed record ErrorNotification
{
    [JsonPropertyName("willRetry")]
    public bool? WillRetry { get; init; }

    [JsonPropertyName("error")]
    public CodexError? Error { get; init; }
}
