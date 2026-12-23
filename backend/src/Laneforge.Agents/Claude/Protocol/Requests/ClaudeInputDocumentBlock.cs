using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Requests;

internal sealed record ClaudeInputDocumentBlock(
    [property: JsonPropertyName("source")] ClaudeBase64Source Source,
    [property: JsonPropertyName("title")] string? Title) : ClaudeInputBlock;
