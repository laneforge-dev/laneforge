using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Requests;

internal sealed record HooksListParams([property: JsonPropertyName("cwds")] IReadOnlyList<string> Cwds);
