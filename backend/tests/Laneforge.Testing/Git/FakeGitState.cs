using Laneforge.Common.Errors;
using Laneforge.Git.Models.Changes;
using Laneforge.Git.Models.Commands;
using Laneforge.Git.Models.Repositories;
using Laneforge.Git.Models.Status;

namespace Laneforge.Testing.Git;

public sealed class FakeGitState
{
    public Dictionary<string, string> BaseBranches { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, string> CurrentBranches { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, Dictionary<string, string>> Branches { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, List<GitWorktree>> Worktrees { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, List<GitStashEntry>> Stashes { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, GitStatus> Statuses { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, string> RemoteUrls { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, HashSet<string>> RemoteBranches { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, GitDivergence> Divergences { get; } = new(StringComparer.Ordinal);
    public Queue<GitMergeResult> MergeResults { get; } = new();
    public List<FakeGitCall> Calls { get; } = [];
    public Dictionary<GitCommand, LaneforgeException> Failures { get; } = [];

    public static string NewSha() => Guid.NewGuid().ToString("N") + "00000000";
}
