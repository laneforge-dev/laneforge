using Laneforge.Core.Abstraction.Git;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.Radar.Exceptions;
using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.Repositories.Extensions;

namespace Laneforge.Host.Features.Radar.Endpoints.RemoveLane;

internal sealed class RemoveLaneCommandHandler(
    ILaneforgeDatabase database,
    RadarLaneResolver laneResolver,
    AgentSessionManager sessions,
    AgentSessionWriter writer,
    IGitWorktreeManager worktrees,
    ConflictRadarService radarService,
    RadarWorktreeWatcher watcher) : ICommandHandler<RemoveLaneCommand>
{
    private const string BranchLanePrefix = "branch:";

    public async ValueTask<Unit> Handle(RemoveLaneCommand command, CancellationToken cancellationToken)
    {
        var repository = await database.Repositories.GetRequiredAsync(command.RepositoryId, cancellationToken);
        var storedLanes = await database.Lanes.ForRepository(repository.Id).ToListAsync(cancellationToken);
        var target = await ResolveAsync(command, storedLanes, cancellationToken);

        var stored = storedLanes.FirstOrDefault(candidate =>
            (target.WorktreePath is not null && string.Equals(candidate.WorktreePath, target.WorktreePath, StringComparison.OrdinalIgnoreCase))
            || (target.Branch is not null && candidate.Branch == target.Branch));
        IReadOnlyList<Guid> affected = [];
        if (stored is not null)
        {
            await sessions.DeleteManagedSessionsAsync(repository.Id, stored.Id, cancellationToken);
            affected = [.. (await database.AgentSessions
                .Where(session => session.LaneId == stored.Id)
                .ToListAsync(cancellationToken)).Select(session => session.Id)];
        }

        if (command.DeleteFromDisk)
        {
            if (target.WorktreePath is not null)
            {
                using (watcher.Suspend(repository.Id, target.WorktreePath))
                {
                    await worktrees.RemoveAsync(repository.Path, target.WorktreePath, force: true, cancellationToken);
                }
            }

            if (target.Branch is not null && !string.Equals(target.Branch, repository.BaseBranch, StringComparison.Ordinal))
            {
                await worktrees.DeleteBranchAsync(repository.Path, target.Branch, force: true, cancellationToken);
            }

            await worktrees.PruneAsync(repository.Path, cancellationToken);

            if (stored is not null)
            {
                database.Lanes.Remove(stored);
                await database.SaveChangesAsync(cancellationToken);
                await writer.TryTouchAllAsync(affected);
            }
        }

        await radarService.RefreshAsync(repository.ToRadarRepository(), cancellationToken);
        return Unit.Value;
    }

    // Radar only lists lanes it can analyse; a lane Laneforge created is still removable when it is missing there.
    private async Task<(string? WorktreePath, string? Branch)> ResolveAsync(
        RemoveLaneCommand command,
        IReadOnlyList<StoredLane> storedLanes,
        CancellationToken cancellationToken)
    {
        try
        {
            var (_, _, lane) = await laneResolver.ResolveAsync(command.RepositoryId, command.LaneId, false, cancellationToken);
            return lane.IsMainWorktree
                ? throw new LaneNotRemovableException(lane.Id, "it is the repository's main worktree.")
                : (lane.WorktreePath, lane.Branch);
        }
        catch (LaneNotFoundException) when (command.LaneId.StartsWith(BranchLanePrefix, StringComparison.Ordinal))
        {
            var branch = command.LaneId[BranchLanePrefix.Length..];
            var stored = storedLanes.FirstOrDefault(candidate => candidate.Branch == branch)
                         ?? throw new LaneNotFoundException(command.RepositoryId, command.LaneId);
            return (stored.WorktreePath, stored.Branch);
        }
    }
}
