namespace Laneforge.Host.Features.LaneGit.Models;

internal sealed record LaneGitTarget(StoredRepository Repository, LaneContract Lane, string WorktreePath, string Branch);
