using Laneforge.Agents.Models.Identity;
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

    public static Task<bool> AnyRunningOnLaneAsync(this IQueryable<AgentSessionRecord> sessions, Guid laneId, CancellationToken cancellationToken) =>
        sessions.Active().AnyAsync(
            session => session.LaneId == laneId
                       && (session.Status == AgentSessionStatusContract.Starting || session.Status == AgentSessionStatusContract.Running),
            cancellationToken);
}
