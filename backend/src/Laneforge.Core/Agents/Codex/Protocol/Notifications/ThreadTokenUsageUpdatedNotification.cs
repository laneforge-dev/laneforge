using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Notifications;

internal sealed record ThreadTokenUsageUpdatedNotification
{
    [JsonPropertyName("tokenUsage")]
    public ThreadTokenUsage? TokenUsage { get; init; }
}
