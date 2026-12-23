using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Requests;

internal sealed record ClaudeInputImageBlock([property: JsonPropertyName("source")] ClaudeBase64Source Source) : ClaudeInputBlock;
