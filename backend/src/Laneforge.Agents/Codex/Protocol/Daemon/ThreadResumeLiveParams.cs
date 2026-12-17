using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Daemon;

internal sealed record ThreadResumeLiveParams([property: JsonPropertyName("threadId")] string ThreadId);
