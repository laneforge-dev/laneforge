using System.Text.Json.Serialization;
using Laneforge.Core.Agents.ClaudeCode.Protocol.Content;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Stream;

internal sealed record ClaudeUserMessage : ClaudeStreamMessage
{
    [JsonPropertyName("message")]
    public ClaudeApiMessage? Message { get; init; }
}
