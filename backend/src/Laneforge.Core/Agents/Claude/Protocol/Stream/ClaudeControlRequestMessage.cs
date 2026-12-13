using System.Text.Json.Serialization;
using Laneforge.Core.Agents.Claude.Protocol.Permissions;

namespace Laneforge.Core.Agents.Claude.Protocol.Stream;

internal sealed record ClaudeControlRequestMessage : ClaudeStreamMessage
{
    [JsonPropertyName("request_id")]
    public string? RequestId { get; init; }

    [JsonPropertyName("request")]
    public ClaudePermissionRequest? Request { get; init; }
}
