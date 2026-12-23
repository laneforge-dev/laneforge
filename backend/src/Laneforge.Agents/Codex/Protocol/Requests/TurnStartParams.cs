using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Requests;

internal sealed record TurnStartParams(
    [property: JsonPropertyName("threadId")] string ThreadId,
    [property: JsonPropertyName("input")] IReadOnlyList<TurnInput> Input,
    [property: JsonPropertyName("model")] string? Model = null,
    [property: JsonPropertyName("effort")] string? Effort = null);
