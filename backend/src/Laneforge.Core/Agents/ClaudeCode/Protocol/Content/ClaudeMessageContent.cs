using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Content;

[JsonConverter(typeof(ClaudeMessageContentConverter))]
internal sealed record ClaudeMessageContent(string? Text, IReadOnlyList<ClaudeContentBlock>? Blocks);
