using System.Text.Json.Serialization;
using Laneforge.Agents.Codex.Protocol.Items;

namespace Laneforge.Agents.Codex.Protocol.Notifications;

internal sealed record ItemStartedNotification
{
    [JsonPropertyName("item")]
    public CodexThreadItem? Item { get; init; }
}
