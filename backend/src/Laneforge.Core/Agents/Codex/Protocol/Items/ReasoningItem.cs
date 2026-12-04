using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Items;

internal sealed record ReasoningItem : CodexThreadItem
{
    [JsonPropertyName("summary")]
    public IReadOnlyList<string?> Summary { get; init; } = [];

    [JsonPropertyName("content")]
    public IReadOnlyList<string?> Content { get; init; } = [];
}
