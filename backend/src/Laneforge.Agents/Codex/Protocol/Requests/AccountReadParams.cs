using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Requests;

internal sealed record AccountReadParams([property: JsonPropertyName("refreshToken")] bool RefreshToken);
