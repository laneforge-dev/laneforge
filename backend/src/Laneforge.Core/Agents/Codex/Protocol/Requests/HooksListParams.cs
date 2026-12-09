using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Requests;

internal sealed record HooksListParams([property: JsonPropertyName("cwds")] IReadOnlyList<string> Cwds);
