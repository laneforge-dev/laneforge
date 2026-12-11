using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Rollout;

internal sealed record RolloutSessionMeta
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("cwd")]
    public string? Cwd { get; init; }

    [JsonPropertyName("git")]
    public RolloutGitInfo? Git { get; init; }

    [JsonPropertyName("thread_source")]
    public string? ThreadSource { get; init; }

    public bool IsGuardianReview => string.Equals(ThreadSource, "guardian_review", StringComparison.Ordinal);
}
