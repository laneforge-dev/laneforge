using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Costs.Insights;
using Laneforge.App.Costs.Models;
using Laneforge.App.Costs.Persistence;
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
            Source = costUsd is null ? null : source,
            OccurredAt = at ?? Now
        };

    public static CostActivity ACostActivity(
        CostActivityKind kind,
        long sequence = 0,
        string? toolUseId = null,
        string? toolName = null,
        AgentToolCategory? category = null,
        string? input = null,
        string? filePath = null,
        int resultLength = 0,
        bool isError = false,
        DateTimeOffset? at = null) =>
        new(sequence, kind, at ?? Now, toolUseId, toolName, category, input, filePath, resultLength, isError);

    public static CostActivity ARead(string path, string id, string toolName = "Read") =>
        ACostActivity(CostActivityKind.ToolStarted, toolUseId: id, toolName: toolName, category: AgentToolCategory.Read, filePath: path);

    public static CostSessionRow ACostSession(
        Guid? repositoryId = null,
        Guid? laneId = null,
        string cwd = "/repo",
        AgentSessionStatusContract status = AgentSessionStatusContract.Stopped,
        string agentId = DefaultAgent,
        AgentSessionKindContract kind = AgentSessionKindContract.Observed,
        bool concise = false,
        bool compact = false,
        string? title = "Agent") =>
        new()
        {
            SessionId = Guid.NewGuid(),
            Title = title,
            AgentId = new AgentId(agentId),
            RepositoryId = repositoryId ?? Guid.NewGuid(),
            LaneId = laneId ?? Guid.NewGuid(),
            Kind = kind,
            Status = status,
            Cwd = cwd,
            ConciseResponses = concise,
            CompactCommandOutput = compact
        };

    public static CostSessionInput ACostInput(CostSessionRow session, IReadOnlyList<CostRecord> records, IReadOnlyList<CostActivity>? activity = null)
    {
        var items = activity ?? [];
        var offset = items.Count == 0 ? 0 : items.Max(item => item.Sequence) + 1;
        for (var index = 0; index < records.Count; index++)
        {
            records[index].SessionId = session.SessionId;
            records[index].EventSequence = offset + index;
        }

        return CostInputs.Build(session, records, new SessionCostActivity(items), DateTimeOffset.MinValue, DateTimeOffset.MaxValue);
    }

    public static CostRecord[] Many(int count, Func<CostRecord> create)
    {
        var records = new CostRecord[count];
        for (var index = 0; index < count; index++)
        {
            records[index] = create();
        }

        return records;
    }
}
