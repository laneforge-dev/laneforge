using Laneforge.Core.Abstraction.Git;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.Repositories.Extensions;

namespace Laneforge.Host.Features.Radar.Services;

[ScopedService]
internal sealed class LaneRemover(
    ILaneforgeDatabase database,
    AgentSessionWriter writer,
    IGitWorktreeManager worktrees,
    ConflictRadarService radarService,
    RadarWorktreeWatcher watcher)
{
    public async Task RemoveFromDiskAsync(
        StoredRepository repository,
        string? worktreePath,
        string? branch,
        CancellationToken cancellationToken)
    {
        if (worktreePath is not null)
        {
            using (watcher.Suspend(repository.Id, worktreePath))
            {
                await worktrees.RemoveAsync(repository.Path, worktreePath, force: true, cancellationToken);
            }
        }

        if (branch is not null && !string.Equals(branch, repository.BaseBranch, StringComparison.Ordinal))
        {
            await worktrees.DeleteBranchAsync(repository.Path, branch, force: true, cancellationToken);
        }

        await worktrees.PruneAsync(repository.Path, cancellationToken);

        var stored = (await database.Lanes.ForRepository(repository.Id).ToListAsync(cancellationToken))
            .FirstOrDefault(candidate =>
                (worktreePath is not null && string.Equals(candidate.WorktreePath, worktreePath, StringComparison.OrdinalIgnoreCase))
                || (branch is not null && candidate.Branch == branch));
        if (stored is not null)
        {
            var affected = (await database.AgentSessions
                    .Where(session => session.LaneId == stored.Id)
                    .ToListAsync(cancellationToken))
                .Select(session => session.Id)
                .ToList();
            database.Lanes.Remove(stored);
            await database.SaveChangesAsync(cancellationToken);
            await writer.TryTouchAllAsync(affected);
        }
    }

    public Task RefreshAsync(StoredRepository repository, CancellationToken cancellationToken) =>
        radarService.RefreshAsync(repository.ToRadarRepository(), cancellationToken);
}
