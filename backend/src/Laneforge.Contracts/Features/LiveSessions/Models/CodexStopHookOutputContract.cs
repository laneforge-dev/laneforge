using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Features.LiveSessions.Models;

public sealed record CodexStopHookOutputContract(
    [property: JsonPropertyName("decision")] string Decision,
    [property: JsonPropertyName("reason")] string Reason);
