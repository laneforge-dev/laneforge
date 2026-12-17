using System.Text.Json.Serialization;

namespace Laneforge.Agents.Models.Events;

public sealed record ErrorRaised(
    string Code = AgentsErrorCodes.TurnFailed,
    [property: JsonPropertyName("text")] string? Detail = null,
    IReadOnlyDictionary<string, string>? Values = null) : AgentEvent;
