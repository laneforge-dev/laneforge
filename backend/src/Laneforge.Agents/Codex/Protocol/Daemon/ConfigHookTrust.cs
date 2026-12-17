using System.Text.Json.Serialization;

namespace Laneforge.Agents.Codex.Protocol.Daemon;

internal sealed record ConfigHookTrust([property: JsonPropertyName("trusted_hash")] string TrustedHash);
