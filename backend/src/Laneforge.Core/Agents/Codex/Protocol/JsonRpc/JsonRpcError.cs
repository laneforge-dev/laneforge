using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.JsonRpc;

internal sealed record JsonRpcError
{
    [JsonPropertyName("code")]
    public int? Code { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }
}
