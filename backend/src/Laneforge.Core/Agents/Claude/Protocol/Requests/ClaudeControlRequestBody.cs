using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Claude.Protocol.Requests;

internal sealed record ClaudeControlRequestBody([property: JsonPropertyName("subtype")] string Subtype);
