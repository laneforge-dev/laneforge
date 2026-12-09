using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Features.LiveSessions.Models;

public sealed record HookOutputContract(
    [property: JsonPropertyName("hookSpecificOutput")] HookSpecificOutputContract HookSpecificOutput);
