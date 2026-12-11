using Laneforge.Host.Features.Agents.Exceptions;

namespace Laneforge.Host.Features.Agents.Extensions;

internal static class AgentSessionStoreExtensions
{
    extension(IStoreSet<AgentSession> sessions)
    {
        internal async Task<AgentSession> GetRequiredAsync(Guid sessionId, CancellationToken cancellationToken) =>
            await sessions.FindAsync(sessionId, cancellationToken)
            ?? throw new AgentNotFoundException(sessionId);

        internal async Task<IReadOnlyList<AgentSession>> ListVisibleAsync(CancellationToken cancellationToken) =>
        [
            .. (await sessions.NewestFirst().ToListAsync(cancellationToken)).Where(session => session.RepositoryId is not null)
        ];
    }
}
