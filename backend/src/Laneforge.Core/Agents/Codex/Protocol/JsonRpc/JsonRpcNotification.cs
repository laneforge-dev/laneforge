using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.JsonRpc;

internal sealed record JsonRpcNotification([property: JsonPropertyName("method")] string Method);
