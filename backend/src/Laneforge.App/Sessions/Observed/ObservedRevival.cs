using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Costs.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Events;
using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Sessions.Observed;

internal static class ObservedRevival
{
    public static async Task<bool> IsBlockedAsync(this ILaneforgeStore store, AgentSessionRecord session, CancellationToken cancellationToken)
    {
        if (session.DeletedAt is not { } deletedAt)
        {
            return false;
        }

        var repositoryDeletedAt = (await store.Repositories.FirstOrDefaultAsync(repository => repository.Id == session.RepositoryId, cancellationToken))?.DeletedAt;
        return repositoryDeletedAt is not { } removedAt || deletedAt < removedAt;
    }

    public static async Task CarryOverAsync(this ILaneforgeStore store, AgentSessionRecord previous, AgentSessionRecord next, CancellationToken cancellationToken)
    {
        next.Id = previous.Id;
        next.CreatedAt = previous.CreatedAt;
        SessionCosts.CarryOver(previous, next);
        next.Revision = previous.Revision + 1;
        next.CostsBookedUntil = await store.CostRecords.LastBookedAsync(previous.Id, cancellationToken);
    }
}
