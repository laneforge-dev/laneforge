using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Requests;

internal sealed record ClaudeInputTextBlock([property: JsonPropertyName("text")] string Text) : ClaudeInputBlock;
