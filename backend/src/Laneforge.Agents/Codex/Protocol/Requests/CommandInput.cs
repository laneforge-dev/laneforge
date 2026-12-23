using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Requests;

internal sealed record CommandInput([property: JsonPropertyName("command")] string Command);
