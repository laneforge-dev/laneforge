using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.JsonRpc;

internal sealed record JsonRpcErrorResponse(
    [property: JsonPropertyName("id")] JsonElement Id,
    [property: JsonPropertyName("error")] JsonRpcError Error);
