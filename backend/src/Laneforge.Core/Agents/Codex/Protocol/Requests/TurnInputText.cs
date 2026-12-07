using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Requests;

internal sealed record TurnInputText([property: JsonPropertyName("text")] string Text) : TurnInput;
