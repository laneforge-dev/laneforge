using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Sessions.Persistence;

internal static class ObservedCursorQueries
{
    public static Task<ObservedCursorRecord?> FindAsync(this IQueryable<ObservedCursorRecord> cursors, string path, CancellationToken cancellationToken) =>
        cursors.FirstOrDefaultAsync(cursor => cursor.Path == path, cancellationToken);

    public static Task<IReadOnlyList<ObservedCursorRecord>> ForSessionAsync(this IQueryable<ObservedCursorRecord> cursors, Guid sessionId, CancellationToken cancellationToken) =>
        cursors.Where(cursor => cursor.SessionId == sessionId).ToListAsync(cancellationToken);

    public static void Set(this IStoreSet<ObservedCursorRecord> cursors, ObservedCursorRecord? existing, string path, Guid sessionId, string cursor, DateTimeOffset lastWriteTime, DateTimeOffset now)
    {
        if (existing is null)
        {
            cursors.Add(new ObservedCursorRecord { Path = path, SessionId = sessionId, Cursor = cursor, LastWriteTime = lastWriteTime, UpdatedAt = now });
            return;
        }

        existing.SessionId = sessionId;
        existing.Cursor = cursor;
        existing.LastWriteTime = lastWriteTime;
        existing.UpdatedAt = now;
        cursors.Update(existing);
    }

    public static async Task<IReadOnlyList<string>> PathsForAsync(this IQueryable<ObservedCursorRecord> cursors, Guid sessionId, CancellationToken cancellationToken)
    {
        var rows = await cursors.ForSessionAsync(sessionId, cancellationToken);
        var paths = new List<string>(rows.Count);
        foreach (var row in rows)
        {
            paths.Add(row.Path);
        }

        return paths;
    }
}
