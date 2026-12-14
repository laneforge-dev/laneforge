using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Requests;

internal sealed record RateLimitsReadParams(
    [property: JsonPropertyName("excludeResetCreditDetails")] bool ExcludeResetCreditDetails);
