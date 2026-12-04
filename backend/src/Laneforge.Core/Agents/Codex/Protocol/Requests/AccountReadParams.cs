using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Requests;

internal sealed record AccountReadParams([property: JsonPropertyName("refreshToken")] bool RefreshToken);
