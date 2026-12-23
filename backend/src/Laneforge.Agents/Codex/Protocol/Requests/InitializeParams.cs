using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Requests;

internal sealed record InitializeParams([property: JsonPropertyName("clientInfo")] ClientInfo ClientInfo);
