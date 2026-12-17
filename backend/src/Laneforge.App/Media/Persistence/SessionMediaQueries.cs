using Laneforge.App.Media.Models;

namespace Laneforge.App.Media.Persistence;

internal static class SessionMediaQueries
{
    public static IQueryable<SessionMediaRecord> ForSession(this IQueryable<SessionMediaRecord> media, Guid sessionId) =>
        media.Where(item => item.SessionId == sessionId);
}
