using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Sessions.Persistence;

internal static class AgentSessionQueries
{
    public static IQueryable<AgentSessionRecord> Active(this IQueryable<AgentSessionRecord> sessions) =>
        sessions.Where(session => session.DeletedAt == null);
}
