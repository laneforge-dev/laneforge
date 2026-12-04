using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Notifications;

internal sealed record CodexError
{
    [JsonPropertyName("message")]
    public string? Message { get; init; }

    [JsonPropertyName("additionalDetails")]
    public string? AdditionalDetails { get; init; }
}
