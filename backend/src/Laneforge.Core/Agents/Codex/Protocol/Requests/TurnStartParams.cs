using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Requests;

internal sealed record TurnStartParams(
    [property: JsonPropertyName("threadId")] string ThreadId,
    [property: JsonPropertyName("input")] IReadOnlyList<TurnInputText> Input);
