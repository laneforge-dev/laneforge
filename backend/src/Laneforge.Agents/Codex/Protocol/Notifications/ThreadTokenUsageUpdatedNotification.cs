using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Notifications;

internal sealed record ThreadTokenUsageUpdatedNotification
{
    [JsonPropertyName("tokenUsage")]
    public ThreadTokenUsage? TokenUsage { get; init; }
}
