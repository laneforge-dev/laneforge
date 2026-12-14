using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Responses;

internal sealed record AccountReadResult
{
    [JsonPropertyName("account")]
    public JsonElement Account { get; init; }

    [JsonPropertyName("requiresOpenaiAuth")]
    public bool? RequiresOpenaiAuth { get; init; }
}
