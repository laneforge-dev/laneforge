using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Requests;

internal sealed record ThreadParams(
    [property: JsonPropertyName("threadId")] string? ThreadId,
    [property: JsonPropertyName("cwd")] string Cwd,
    [property: JsonPropertyName("sandbox")] string Sandbox,
    [property: JsonPropertyName("approvalPolicy")] string ApprovalPolicy,
    [property: JsonPropertyName("developerInstructions")] string? DeveloperInstructions);
