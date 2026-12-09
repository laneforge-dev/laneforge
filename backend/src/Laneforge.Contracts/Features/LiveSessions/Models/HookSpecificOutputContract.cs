using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Features.LiveSessions.Models;

public sealed record HookSpecificOutputContract(
    [property: JsonPropertyName("hookEventName")] string HookEventName,
    [property: JsonPropertyName("additionalContext"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? AdditionalContext = null,
    [property: JsonPropertyName("permissionDecision"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? PermissionDecision = null);
