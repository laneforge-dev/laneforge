using Laneforge.App.Costs.Models;
using Laneforge.App.Persistence;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Costs.Persistence;

internal static class CostRecordRow
{
    public static CostRecord Read(ref StoreRowReader row) => new()
    {
        SessionId = row.Get<Guid>(0),
        EventSequence = row.Get<long>(1),
        Model = row.GetString(2),
        InputTokens = row.Get<long>(3),
        CachedInputTokens = row.Get<long>(4),
        CacheWriteTokens = row.Get<long>(5),
        CacheWriteLongTokens = row.Get<long>(6),
        OutputTokens = row.Get<long>(7),
        ReasoningTokens = row.Get<long>(8),
        ContextTokens = row.GetNullable<long>(9),
        ContextWindow = row.GetNullable<long>(10),
        CostUsd = row.GetNullable<double>(11),
        Source = row.GetString(12) is { } source ? CostSourceContractText.Parse(source) : null,
        OccurredAt = row.Get<DateTimeOffset>(13)
    };
}
