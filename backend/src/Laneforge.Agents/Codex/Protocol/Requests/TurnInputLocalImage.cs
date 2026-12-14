using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Requests;

internal sealed record TurnInputLocalImage([property: JsonPropertyName("path")] string Path) : TurnInput;
