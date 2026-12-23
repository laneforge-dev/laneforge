using System.Text.Json.Serialization;

namespace Laneforge.Agents.Models.Events;

public sealed record RetryScheduled(
    string Code = AgentsErrorCodes.RetryScheduled,
    [property: JsonPropertyName("text")] string? Detail = null,
    IReadOnlyDictionary<string, string>? Values = null) : AgentEvent;
