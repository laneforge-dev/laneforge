using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Costs.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.Testing.Builders;

internal static class CostBuilders
{
    public const string DefaultAgent = "claude-code";
    public const string DefaultModel = "claude-sonnet-5-5";

    public static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    public static AgentUsage AUsage(
        string? model = DefaultModel,
        long input = 1000,
        long cached = 0,
        long write = 0,
        long output = 100,
        long reasoning = 0,
        long writeLong = 0,
        long? context = null,
        long? window = null,
        DateTimeOffset? at = null) =>
        new(model, input, cached, write, output, reasoning, writeLong, context, window, null, at, null);

    public static CostRecord ACostRecord(
        Guid? sessionId = null,
        double? costUsd = 0.1,
        string? model = DefaultModel,
        long input = 1000,
        long cached = 0,
        long write = 0,
        long output = 100,
        long sequence = 1,
        DateTimeOffset? at = null,
        CostSourceContract? source = CostSourceContract.Reported,
        Guid? repositoryId = null,
        Guid? laneId = null,
        string agentId = DefaultAgent,
        long? context = null,
        long? window = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId ?? Guid.NewGuid(),
            RepositoryId = repositoryId ?? Guid.Empty,
            LaneId = laneId ?? Guid.Empty,
            AgentId = new AgentId(agentId),
            EventSequence = sequence,
            Model = model,
            InputTokens = input,
            CachedInputTokens = cached,
            CacheWriteTokens = write,
            OutputTokens = output,
            ContextTokens = context,
            ContextWindow = window,
            CostUsd = costUsd,
            CostSource = costUsd is null ? null : source,
            OccurredAt = at ?? Now
        };
}
