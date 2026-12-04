using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.JsonRpc;

internal sealed record JsonRpcRequest<TParams>(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("method")] string Method,
    [property: JsonPropertyName("params")] TParams Params);
