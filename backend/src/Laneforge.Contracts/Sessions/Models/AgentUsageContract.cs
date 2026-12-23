namespace Laneforge.Contracts.Sessions.Models;

public sealed record AgentUsageContract(
    string? Model,
    long InputTokens,
    long CachedInputTokens,
    long CacheWriteTokens,
    long OutputTokens,
    long ReasoningTokens,
    long? ContextTokens,
    long? ContextWindow,
    DateTimeOffset? OccurredAt,
    string? SubstituteModel);
