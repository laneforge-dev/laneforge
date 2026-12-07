using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Requests;

internal sealed record RateLimitsReadParams(
    [property: JsonPropertyName("excludeResetCreditDetails")] bool ExcludeResetCreditDetails);
