using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Requests;

internal sealed record ThreadDeleteParams([property: JsonPropertyName("threadId")] string ThreadId);
