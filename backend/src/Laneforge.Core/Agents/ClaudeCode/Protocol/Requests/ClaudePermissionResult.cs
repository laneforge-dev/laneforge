using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Requests;

internal sealed record ClaudePermissionResult(
    [property: JsonPropertyName("behavior")] string Behavior,
    [property: JsonPropertyName("updatedInput")] JsonElement? UpdatedInput = null,
    [property: JsonPropertyName("updatedPermissions")] JsonElement? UpdatedPermissions = null,
    [property: JsonPropertyName("message")] string? Message = null);
