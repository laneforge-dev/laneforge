using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Requests;

internal sealed record CommandInput([property: JsonPropertyName("command")] string Command);
