using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Agents.Claude.Protocol.Content;
using Laneforge.Agents.Claude.Protocol.Usage;

namespace Laneforge.Agents.Claude.Protocol.Stream;

internal sealed record ClaudeAssistantMessage : ClaudeStreamMessage
{
    [JsonPropertyName("message")]
    public ClaudeApiMessage? Message { get; init; }

    [JsonPropertyName("parent_tool_use_id")]
    public string? ParentToolUseId { get; init; }

    [JsonPropertyName("error")]
    public JsonElement Error { get; init; }

    [JsonPropertyName("usage_report")]
    public ClaudeUsageReport? UsageReport { get; init; }

    [JsonIgnore]
    public bool IsApiError => Error.ValueKind == JsonValueKind.String;
}
