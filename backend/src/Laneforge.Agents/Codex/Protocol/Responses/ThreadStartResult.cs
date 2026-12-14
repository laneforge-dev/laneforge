using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Responses;

internal sealed record ThreadStartResult
{
    [JsonPropertyName("thread")]
    public ThreadRef? Thread { get; init; }

    [JsonPropertyName("model")]
    public string? Model { get; init; }
}
