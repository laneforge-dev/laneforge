using System.Text.Json.Serialization;
using Laneforge.Core.Agents.Codex.Protocol.Items;

namespace Laneforge.Core.Agents.Codex.Protocol.Notifications;

internal sealed record ItemCompletedNotification
{
    [JsonPropertyName("item")]
    public CodexThreadItem? Item { get; init; }
}
