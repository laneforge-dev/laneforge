using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.JsonRpc;

internal sealed record JsonRpcResult<TResult>(
    [property: JsonPropertyName("id")] JsonElement Id,
    [property: JsonPropertyName("result")] TResult Result);
