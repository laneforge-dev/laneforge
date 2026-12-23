namespace Laneforge.Agents.Models.Events;

public sealed record AgentUsage(
    string? Model,
    long InputTokens,
    long CachedInputTokens,
    long CacheWriteTokens,
    long OutputTokens,
    long ReasoningTokens,
    long CacheWriteLongTokens,
    long? ContextTokens,
    long? ContextWindow,
    string? MessageId,
    DateTimeOffset? OccurredAt,
    string? Branch)
{
    public string? SubstituteModel { get; init; }
}
