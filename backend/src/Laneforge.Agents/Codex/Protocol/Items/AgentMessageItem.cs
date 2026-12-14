using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Items;

internal sealed record AgentMessageItem : CodexThreadItem
{
    [JsonPropertyName("text")]
    public string? Text { get; init; }
}
