using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Items;

internal sealed record ImageGenerationItem : CodexThreadItem
{
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("savedPath")]
    public string? SavedPath { get; init; }

    [JsonPropertyName("revisedPrompt")]
    public string? RevisedPrompt { get; init; }

    [JsonPropertyName("result")]
    public string? Result { get; init; }

    [JsonPropertyName("failure")]
    public JsonElement Failure { get; init; }
}
