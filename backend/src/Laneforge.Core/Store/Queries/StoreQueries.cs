using SQLite.Framework;
using SQLite.Framework.Enums;

namespace Laneforge.Core.Store.Queries;

internal static class StoreQueries
{
    public static IQueryable<StoredRepository> OrderByName(this IQueryable<StoredRepository> repositories) =>
        repositories
            .OrderBy(repository => SQLiteFunctions.Collate(repository.Name, SQLiteCollation.NoCase))
            .ThenBy(repository => repository.Path);

    public static IQueryable<StoredLane> ForRepository(this IQueryable<StoredLane> lanes, Guid repositoryId) =>
        lanes
            .Where(lane => lane.RepositoryId == repositoryId)
            .OrderBy(lane => lane.CreatedAt)
            .ThenBy(lane => lane.Name);

    public static IQueryable<AgentSession> NewestFirst(this IQueryable<AgentSession> sessions) =>
        sessions
            .OrderByDescending(session => session.UpdatedAt)
            .ThenBy(session => session.Id);

    public static IQueryable<AgentSession> WithExternalId(
        this IQueryable<AgentSession> sessions,
        AgentVendor vendor,
        string externalSessionId) =>
        sessions.Where(session => session.Vendor == vendor && session.ExternalSessionId == externalSessionId);

    public static IQueryable<AgentEventRecord> ForSession(
        this IQueryable<AgentEventRecord> events,
        Guid sessionId,
        long afterSequence,
        int limit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(limit);
        return events
            .Where(agentEvent => agentEvent.SessionId == sessionId && agentEvent.Sequence > afterSequence)
            .OrderBy(agentEvent => agentEvent.Sequence)
            .Take(limit);
    }

    public static IQueryable<AgentEventRecord> LatestForSession(
        this IQueryable<AgentEventRecord> events,
        Guid sessionId,
        long beforeSequence,
        int limit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(limit);
        var upper = beforeSequence > 0 ? beforeSequence : long.MaxValue;
        return events
            .Where(agentEvent => agentEvent.SessionId == sessionId && agentEvent.Sequence < upper)
            .OrderByDescending(agentEvent => agentEvent.Sequence)
            .Take(limit);
    }

    public static IQueryable<AgentEventRecord> LatestOfKind(this IQueryable<AgentEventRecord> events, Guid sessionId, string kind) =>
        events
            .Where(agentEvent => agentEvent.SessionId == sessionId && agentEvent.Kind == kind)
            .OrderByDescending(agentEvent => agentEvent.Sequence)
            .Take(1);

    public static IQueryable<AgentEventRecord> OfKindsSince(
        this IQueryable<AgentEventRecord> events,
        IReadOnlyList<string> kinds,
        DateTimeOffset createdFrom)
    {
        var from = createdFrom.ToUniversalTime();
        return events
            .Where(agentEvent => kinds.Contains(agentEvent.Kind) && agentEvent.CreatedAt >= from)
            .OrderBy(agentEvent => agentEvent.SessionId)
            .ThenBy(agentEvent => agentEvent.Sequence);
    }

    public static IQueryable<ResolvedPendingInput> NewestResolved(this IQueryable<ResolvedPendingInput> inputs, int limit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(limit);
        return inputs
            .OrderByDescending(input => input.ResolvedAt)
            .ThenBy(input => input.Id)
            .Take(limit);
    }
}
