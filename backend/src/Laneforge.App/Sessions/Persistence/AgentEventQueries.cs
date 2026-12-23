using System.Text.Json;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Costs.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Sessions.Persistence;

internal static class AgentEventQueries
{
    public static async Task<long> NextEventSequenceAsync(this ILaneforgeStore store, Guid sessionId, CancellationToken cancellationToken)
    {
        var last = await store.AgentEvents.Where(agentEvent => agentEvent.SessionId == sessionId)
            .OrderByDescending(agentEvent => agentEvent.Sequence)
            .Select(agentEvent => agentEvent.Sequence)
            .FirstValueOrDefaultAsync(cancellationToken);
        return (last > 0 ? last : await store.CostRecords.LastSequenceAsync(sessionId, cancellationToken)) + 1;
    }

    public static AgentEventRecord Append(this IStoreSet<AgentEventRecord> events, Guid sessionId, long sequence, AgentEvent agentEvent, DateTimeOffset now)
    {
        var record = new AgentEventRecord
        {
            SessionId = sessionId,
            Sequence = sequence,
            Kind = AgentEventKinds.Of(agentEvent),
            Payload = JsonSerializer.Serialize(agentEvent, AgentEventJsonContext.Default.AgentEvent),
            CreatedAt = now
        };
        events.Add(record);
        return record;
    }

    public static AgentEvent ReadEvent(AgentEventRecord record)
    {
        try
        {
            return JsonSerializer.Deserialize(record.Payload, AgentEventJsonContext.Default.AgentEvent) ?? new ErrorRaised(AgentsErrorCodes.EventUnreadable);
        }
        catch (JsonException)
        {
            return new ErrorRaised(AgentsErrorCodes.EventUnreadable);
        }
    }

    public static Task<IReadOnlyList<AgentEventRecord>> ForSessionAsync(this IQueryable<AgentEventRecord> events, Guid sessionId, long after, int limit, CancellationToken cancellationToken) =>
        events.Where(agentEvent => agentEvent.SessionId == sessionId && agentEvent.Sequence > after)
            .OrderBy(agentEvent => agentEvent.Sequence)
            .Take(limit)
            .ToListAsync(cancellationToken);

    public static async Task<IReadOnlyList<AgentEventRecord>> LatestForSessionAsync(this IQueryable<AgentEventRecord> events, Guid sessionId, long? before, int limit, CancellationToken cancellationToken)
    {
        var query = events.Where(agentEvent => agentEvent.SessionId == sessionId);
        if (before is { } upper)
        {
            query = query.Where(agentEvent => agentEvent.Sequence < upper);
        }

        var latest = await query.OrderByDescending(agentEvent => agentEvent.Sequence).Take(limit).ToListAsync(cancellationToken);
        var ordered = new AgentEventRecord[latest.Count];
        for (var index = 0; index < latest.Count; index++)
        {
            ordered[latest.Count - 1 - index] = latest[index];
        }

        return ordered;
    }

    public static Task<int> DeleteForSessionAsync(this IQueryable<AgentEventRecord> events, Guid sessionId, CancellationToken cancellationToken) =>
        events.Where(agentEvent => agentEvent.SessionId == sessionId).ExecuteDeleteAsync(cancellationToken);
}
