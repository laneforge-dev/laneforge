using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Requests;

internal sealed record ClaudeInputImageBlock([property: JsonPropertyName("source")] ClaudeBase64Source Source) : ClaudeInputBlock;
