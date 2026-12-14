using System.Text.Json.Serialization;

namespace Laneforge.Agents.Claude.Protocol.Auth;

internal sealed record ClaudeAuthStatusJson
{
    [JsonPropertyName("loggedIn")]
    public bool? LoggedIn { get; init; }

    [JsonPropertyName("authMethod")]
    public string? AuthMethod { get; init; }

    [JsonPropertyName("email")]
    public string? Email { get; init; }

    [JsonPropertyName("loginExpiresAt")]
    public string? LoginExpiresAt { get; init; }

    [JsonPropertyName("apiKeySource")]
    public string? ApiKeySource { get; init; }
}
