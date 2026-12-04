using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Responses;

internal sealed record ThreadRef
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }
}
