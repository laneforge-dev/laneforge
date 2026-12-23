using System.Text.Json.Serialization;
using Laneforge.Agents.Codex.Protocol.Items;

namespace Laneforge.Agents.Codex.Protocol.Notifications;

internal sealed record ItemCompletedNotification
{
    [JsonPropertyName("item")]
    public CodexThreadItem? Item { get; init; }
}
