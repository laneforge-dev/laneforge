namespace Laneforge.Core.Agents.Models;

internal sealed record AgentUsage(
    string? Model,
    long InputTokens,
    long CachedInputTokens,
    long CacheWriteTokens,
    long OutputTokens,
    long ReasoningTokens = 0,
    long CacheWriteLongTokens = 0,
    long? ContextTokens = null,
    long? ContextWindow = null,
    string? MessageId = null,
    DateTimeOffset? OccurredAt = null,
    string? Branch = null);
