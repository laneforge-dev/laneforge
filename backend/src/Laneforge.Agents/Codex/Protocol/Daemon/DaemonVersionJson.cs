using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Daemon;

internal sealed record DaemonVersionJson
{
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("cliVersion")]
    public string? CliVersion { get; init; }

    [JsonPropertyName("appServerVersion")]
    public string? AppServerVersion { get; init; }

    [JsonPropertyName("socketPath")]
    public string? SocketPath { get; init; }
}
