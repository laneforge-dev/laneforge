using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Requests;

internal sealed record ThreadDeleteParams([property: JsonPropertyName("threadId")] string ThreadId);
