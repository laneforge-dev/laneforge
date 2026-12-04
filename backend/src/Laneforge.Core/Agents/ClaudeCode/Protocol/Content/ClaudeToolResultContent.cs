using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Content;

[JsonConverter(typeof(ClaudeToolResultContentConverter))]
internal sealed record ClaudeToolResultContent(string? Text, IReadOnlyList<ClaudeToolResultPart>? Parts);
