using Laneforge.Cli.Commands.Radar.Models;
using Laneforge.Git.Models.Overlaps;
using Laneforge.Git.Models.Repositories;

namespace Laneforge.Cli.Commands.Radar;

internal static class RadarCandidates
{
    public static IReadOnlyList<RadarCandidate> From(
        GitRepositoryLocation location,
        string baseCommit,
        IReadOnlyList<GitBranch> branches,
        IReadOnlyList<GitWorktree> worktrees)
    {
        var usable = worktrees.Where(worktree => worktree is { IsBare: false, IsPrunable: false }).ToArray();
        var byBranch = usable.Where(worktree => worktree.Branch is not null).ToDictionary(worktree => worktree.Branch!, StringComparer.Ordinal);
        var candidates = new List<RadarCandidate>(branches.Count);
        foreach (var branch in branches)
        {
            candidates.Add(new RadarCandidate(
                new RadarLaneQuery("branch:" + branch.Name, branch.Name, location.MainWorktreePath, baseCommit, branch.HeadCommit, byBranch.GetValueOrDefault(branch.Name)?.Path),
                string.Equals(branch.Name, location.BaseBranch, StringComparison.Ordinal)));
        }

        foreach (var worktree in usable.Where(worktree => worktree.Branch is null))
        {
            candidates.Add(new RadarCandidate(
                new RadarLaneQuery("worktree:" + worktree.Path, Path.GetFileName(worktree.Path), location.MainWorktreePath, baseCommit, worktree.HeadCommit, worktree.Path),
                false));
        }

        candidates.Sort(static (first, second) => string.CompareOrdinal(first.Query.DisplayName, second.Query.DisplayName));
        return candidates;
    }
}
