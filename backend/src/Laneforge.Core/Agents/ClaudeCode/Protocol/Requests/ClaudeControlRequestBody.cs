using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Requests;

internal sealed record ClaudeControlRequestBody([property: JsonPropertyName("subtype")] string Subtype);
