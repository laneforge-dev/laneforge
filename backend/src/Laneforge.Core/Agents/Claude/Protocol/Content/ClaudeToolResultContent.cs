using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Claude.Protocol.Content;

[JsonConverter(typeof(ClaudeToolResultContentConverter))]
internal sealed record ClaudeToolResultContent(string? Text, IReadOnlyList<ClaudeToolResultPart>? Parts);
