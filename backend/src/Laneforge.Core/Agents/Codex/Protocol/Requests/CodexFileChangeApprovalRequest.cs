using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Requests;

internal sealed record CodexFileChangeApprovalRequest
{
    [JsonPropertyName("itemId")]
    public string? ItemId { get; init; }

    [JsonPropertyName("grantRoot")]
    public string? GrantRoot { get; init; }

    [JsonPropertyName("reason")]
    public string? Reason { get; init; }
}
