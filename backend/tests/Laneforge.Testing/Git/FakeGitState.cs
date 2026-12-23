using System.Collections.Concurrent;
using Laneforge.Common.Errors;
using Laneforge.Git.Models.Changes;
using Laneforge.Git.Models.Commands;
using Laneforge.Git.Models.History;
using Laneforge.Git.Models.Repositories;
using Laneforge.Git.Models.Status;

namespace Laneforge.Testing.Git;

public sealed class FakeGitState
{
    private readonly List<FakeGitCall> _calls = [];

    public Dictionary<string, string> BaseBranches { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, string> CurrentBranches { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, Dictionary<string, string>> Branches { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, List<GitWorktree>> Worktrees { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, List<GitStashEntry>> Stashes { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, List<GitCommit>> Commits { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, GitStatus> Statuses { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, string> RemoteUrls { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, HashSet<string>> RemoteBranches { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, GitDivergence> Divergences { get; } = new(StringComparer.Ordinal);
    public Queue<GitMergeResult> MergeResults { get; } = new();
    public ConcurrentQueue<GitMergeRequest> MergeRequests { get; } = new();
    public ConcurrentQueue<string> LocalMergeBases { get; } = new();
    public IReadOnlyList<FakeGitCall> Calls
    {
        get
        {
            lock (_calls)
            {
                return [.. _calls];
            }
        }
    }

    public Dictionary<GitCommand, LaneforgeException> Failures { get; } = [];

    public void Record(FakeGitCall call)
    {
        lock (_calls)
        {
            _calls.Add(call);
        }
    }

    public static string NewSha() => Guid.NewGuid().ToString("N") + "00000000";
}
