using Laneforge.Agents.Models.Identity;
using Laneforge.App.Costs.UsageLimits.Models;
using Laneforge.App.Persistence;

namespace Laneforge.App.Costs.UsageLimits.Persistence;

internal static class UsageLimitQueries
{
    public static Task<UsageLimitSnapshotRecord?> FindAsync(this IQueryable<UsageLimitSnapshotRecord> snapshots, AgentId agentId, CancellationToken cancellationToken) =>
        snapshots.Where(snapshot => snapshot.AgentId == agentId).FirstOrDefaultAsync(cancellationToken);
}
