using System.Text.Json.Serialization;
using Laneforge.Agents.Claude.Protocol.Permissions;

namespace Laneforge.Agents.Claude.Protocol.Stream;

internal sealed record ClaudeControlRequestMessage : ClaudeStreamMessage
{
    [JsonPropertyName("request_id")]
    public string? RequestId { get; init; }

    [JsonPropertyName("request")]
    public ClaudePermissionRequest? Request { get; init; }
}
