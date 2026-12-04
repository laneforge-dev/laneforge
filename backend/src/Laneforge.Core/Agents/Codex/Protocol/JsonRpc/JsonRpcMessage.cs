using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.JsonRpc;

internal sealed record JsonRpcMessage
{
    [JsonPropertyName("id")]
    public JsonElement Id { get; init; }

    [JsonPropertyName("method")]
    public string? Method { get; init; }

    [JsonPropertyName("params")]
    public JsonElement Params { get; init; }

    [JsonPropertyName("result")]
    public JsonElement Result { get; init; }

    [JsonPropertyName("error")]
    public JsonRpcError? Error { get; init; }

    [JsonIgnore]
    public bool HasId => Id.ValueKind != JsonValueKind.Undefined;

    [JsonIgnore]
    public long? NumericId => Id.ValueKind == JsonValueKind.Number && Id.TryGetInt64(out var value) ? value : null;
}
