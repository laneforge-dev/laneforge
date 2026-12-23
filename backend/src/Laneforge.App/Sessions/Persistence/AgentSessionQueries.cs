using System.Text;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Persistence;

internal static class AgentSessionQueries
{
    public static IQueryable<AgentSessionRecord> Active(this IQueryable<AgentSessionRecord> sessions) =>
        sessions.Where(session => session.DeletedAt == null);

    public static async Task<AgentSessionRecord> GetRequiredAsync(this IQueryable<AgentSessionRecord> sessions, Guid sessionId, CancellationToken cancellationToken) =>
        await sessions.FindActiveAsync(sessionId, cancellationToken) ?? throw new SessionNotFoundException(sessionId);

    public static Task<AgentSessionRecord?> FindActiveAsync(this IQueryable<AgentSessionRecord> sessions, Guid sessionId, CancellationToken cancellationToken) =>
        sessions.Active().FirstOrDefaultAsync(session => session.Id == sessionId, cancellationToken);

    public static Task<AgentSessionRecord?> FindAnyAsync(this IQueryable<AgentSessionRecord> sessions, Guid sessionId, CancellationToken cancellationToken) =>
        sessions.FirstOrDefaultAsync(session => session.Id == sessionId, cancellationToken);

    public static Task<AgentSessionRecord?> FindByExternalIdAsync(this IQueryable<AgentSessionRecord> sessions, AgentId agentId, string externalSessionId, CancellationToken cancellationToken) =>
        sessions.FirstOrDefaultAsync(session => session.AgentId == agentId && session.ExternalSessionId == externalSessionId, cancellationToken);

    public static IQueryable<AgentSessionRecord> ForLane(this IQueryable<AgentSessionRecord> sessions, Guid laneId) =>
        sessions.Active().Where(session => session.LaneId == laneId);

    public static Task<IReadOnlyList<AgentSessionRecord>> ForLaneIncludingDeletingAsync(this IQueryable<AgentSessionRecord> sessions, Guid laneId, CancellationToken cancellationToken) =>
        sessions.Where(session => session.LaneId == laneId && session.DeletedAt == null).ToListAsync(cancellationToken);

    public static async Task<AgentSessionPage> RecentAsync(
        this IQueryable<AgentSessionRecord> sessions,
        IStoreSqlReader sql,
        Guid? laneId,
        bool includeArchived,
        AgentSessionListCursor? after,
        int take,
        CancellationToken cancellationToken)
    {
        var parameters = new List<StoreParameter>(4) { new("@take", (long)take + 1) };
        var query = new StringBuilder($"SELECT {AgentSessionColumns.Id}, {AgentSessionColumns.UpdatedAt} FROM {AgentSessionTable.Name} WHERE {AgentSessionColumns.DeletedAt} IS NULL");
        if (!includeArchived)
        {
            query.Append($" AND {AgentSessionColumns.ArchivedAt} IS NULL");
        }

        if (laneId is { } lane)
        {
            query.Append($" AND {AgentSessionColumns.LaneId} = @lane_id");
            parameters.Add(new StoreParameter("@lane_id", lane));
        }

        if (after is { } cursor)
        {
            query.Append($" AND ({AgentSessionColumns.UpdatedAt}, {AgentSessionColumns.Id}) < (@after_updated_at, @after_id)");
            parameters.Add(new StoreParameter("@after_updated_at", cursor.UpdatedAt));
            parameters.Add(new StoreParameter("@after_id", cursor.Id));
        }

        query.Append($" ORDER BY {AgentSessionColumns.UpdatedAt} DESC, {AgentSessionColumns.Id} DESC LIMIT @take");
        var keys = await sql.QueryAsync(query.ToString(), parameters, ReadCursor, cancellationToken);
        var count = Math.Min(keys.Count, take);
        if (count == 0)
        {
            return new AgentSessionPage([], null);
        }

        var ids = new List<Guid>(count);
        for (var index = 0; index < count; index++)
        {
            ids.Add(keys[index].Id);
        }

        var rows = await sessions.Where(session => ids.Contains(session.Id)).ToListAsync(cancellationToken);
        var byId = new Dictionary<Guid, AgentSessionRecord>(rows.Count);
        foreach (var row in rows)
        {
            byId[row.Id] = row;
        }

        var page = new List<AgentSessionRecord>(count);
        foreach (var id in ids)
        {
            if (byId.TryGetValue(id, out var row))
            {
                page.Add(row);
            }
        }

        return new AgentSessionPage(page, keys.Count > take ? keys[count - 1] : null);
    }

    public static Task<bool> AnyRunningOnLaneAsync(this IQueryable<AgentSessionRecord> sessions, Guid laneId, CancellationToken cancellationToken) =>
        sessions.Active().AnyAsync(
            session => session.LaneId == laneId
                       && (session.Status == AgentSessionStatusContract.Starting || session.Status == AgentSessionStatusContract.Running),
            cancellationToken);

    private static AgentSessionListCursor ReadCursor(ref StoreRowReader row) => new(row.Get<DateTimeOffset>(1), row.Get<Guid>(0));
}
