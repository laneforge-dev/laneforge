using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Daemon;

internal sealed record ThreadUnsubscribeParams([property: JsonPropertyName("threadId")] string ThreadId);
