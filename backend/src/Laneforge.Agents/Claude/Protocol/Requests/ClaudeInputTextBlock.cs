using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Requests;

internal sealed record ClaudeInputTextBlock([property: JsonPropertyName("text")] string Text) : ClaudeInputBlock;
