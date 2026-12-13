using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Claude.Protocol.Content;

[JsonConverter(typeof(ClaudeMessageContentConverter))]
internal sealed record ClaudeMessageContent(string? Text, IReadOnlyList<ClaudeContentBlock>? Blocks);
