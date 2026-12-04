using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Requests;

internal sealed record ApprovalDecisionResult([property: JsonPropertyName("decision")] string Decision);
