using System.Text.Json.Serialization;
using Laneforge.Core.Agents.Codex.Protocol.Items;

namespace Laneforge.Core.Agents.Codex.Protocol.Notifications;

internal sealed record ItemStartedNotification
{
    [JsonPropertyName("item")]
    public CodexThreadItem? Item { get; init; }
}
