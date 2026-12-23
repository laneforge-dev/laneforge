using Laneforge.Common.Errors;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Abstraction.Repositories;
using Laneforge.Git.Abstraction.Transactions;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Changes;
using Laneforge.Git.Models.Commands;
using Laneforge.Git.Models.History;
using Laneforge.Git.Models.Installation;
using Laneforge.Git.Models.Repositories;
using Laneforge.Git.Models.Status;
using Laneforge.Git.Models.Transactions;

namespace Laneforge.Testing.Git;

public sealed class FakeGitRepository(FakeGit git, string path, IGitJournal? journal)
    : IGitRepository, IGitWorktrees, IGitBranches, IGitStash, IGitRemotes
{
    private FakeGitState State => git.State;

    public string Path { get; } = path;
    public IGitWorktrees Worktree => this;
    public IGitBranches Branch => this;
    public IGitStash Stash => this;
    public IGitRemotes Remote => this;

    public Task<string?> TopLevelAsync(CancellationToken cancellationToken) =>
        Run(GitCommand.RevParse, FakeGitRule.NotNeeded, () => State.BaseBranches.ContainsKey(Path) ? Path : null, cancellationToken);

    public Task<GitRepositorySummary> SummaryAsync(CancellationToken cancellationToken) =>
        Run(GitCommand.ForEachRef, FakeGitRule.NotNeeded,
            () => new GitRepositorySummary(Path, State.CurrentBranches.GetValueOrDefault(Path), null, State.BaseBranches.GetValueOrDefault(Path)),
            cancellationToken);

    public Task<GitStatus> StatusAsync(GitStatusOptions options, CancellationToken cancellationToken) =>
        Run(GitCommand.Status, FakeGitRule.NotNeeded, () => State.Statuses.TryGetValue(Path, out var status) ? status : CleanStatus(), cancellationToken);

    public Task<IReadOnlyList<GitFileChange>> ChangesAsync(GitDiffRange range, CancellationToken cancellationToken) =>
        Run<IReadOnlyList<GitFileChange>>(GitCommand.Diff, FakeGitRule.NotNeeded, () => [], cancellationToken);

    public Task<IReadOnlyList<GitFileDiff>> DiffAsync(GitDiffRange range, CancellationToken cancellationToken) =>
        Run<IReadOnlyList<GitFileDiff>>(GitCommand.Diff, FakeGitRule.NotNeeded, () => [], cancellationToken);

    public Task<IReadOnlyList<GitCommit>> LogAsync(GitLogRange range, CancellationToken cancellationToken) =>
        Run<IReadOnlyList<GitCommit>>(GitCommand.Log, FakeGitRule.NotNeeded, () => State.Commits.TryGetValue(Path, out var commits) ? [.. commits.Take(range.Limit)] : [], cancellationToken);

    public Task<GitFileContent?> ShowAsync(string revision, string path, GitShowOptions options, CancellationToken cancellationToken) =>
        Run<GitFileContent?>(GitCommand.Show, FakeGitRule.NotNeeded, () => null, cancellationToken);

    public Task<GitFilePair> ShowPairAsync(string baseRevision, string headRevision, string path, GitShowOptions options, CancellationToken cancellationToken) =>
        Run(GitCommand.Show, FakeGitRule.NotNeeded, () => new GitFilePair(null, null), cancellationToken);

    public Task<string?> RevParseAsync(string revision, CancellationToken cancellationToken) =>
        Run(GitCommand.RevParse, FakeGitRule.NotNeeded, () => BranchHead(revision), cancellationToken);

    public Task<IReadOnlyList<string>?> ParentsAsync(string commit, CancellationToken cancellationToken) =>
        Run<IReadOnlyList<string>?>(GitCommand.RevList, FakeGitRule.NotNeeded, () => null, cancellationToken);

    public Task<string?> MergeBaseAsync(string first, string second, CancellationToken cancellationToken) =>
        Run<string?>(GitCommand.MergeBase, FakeGitRule.NotNeeded, () => null, cancellationToken);

    public Task<GitDivergence> DivergenceAsync(string baseRevision, string headRevision, CancellationToken cancellationToken) =>
        Run(GitCommand.RevList, FakeGitRule.NotNeeded, () => State.Divergences.GetValueOrDefault(Path), cancellationToken);

    public Task<IReadOnlyList<string>> RevertedCommitsAsync(string fork, string baseRevision, CancellationToken cancellationToken) =>
        Run<IReadOnlyList<string>>(GitCommand.Log, FakeGitRule.NotNeeded, () => [], cancellationToken);

    public Task<GitCommitted> CommitAsync(GitCommitRequest request, CancellationToken cancellationToken) =>
        Run(GitCommand.Commit, FakeGitRule.Supported, () =>
        {
            var sha = FakeGitState.NewSha();
            if (State.CurrentBranches.TryGetValue(Path, out var branch) && State.Branches.TryGetValue(Path, out var branches))
            {
                branches[branch] = sha;
            }

            return new GitCommitted(sha);
        }, cancellationToken);

    public Task RestoreAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken) =>
        Run(GitCommand.Restore, FakeGitRule.NotNeeded, () => true, cancellationToken);

    public Task<GitMergePreflight> PreflightMergeAsync(string target, CancellationToken cancellationToken) =>
        Run(GitCommand.MergeTree, FakeGitRule.NotNeeded, () =>
            State.MergeResults.TryPeek(out var result) && result.Outcome == GitMergeOutcome.Conflicts
                ? new GitMergePreflight(false, null, result.ConflictedFiles)
                : new GitMergePreflight(true, null, []), cancellationToken);

    public Task<GitMergeResult> MergeAsync(GitMergeRequest request, CancellationToken cancellationToken) =>
        Run(GitCommand.Merge, FakeGitRule.Supported, () =>
        {
            State.MergeRequests.Enqueue(request);
            return NextMergeResult();
        }, cancellationToken);

    public Task<GitMergeResult> PullAsync(CancellationToken cancellationToken) =>
        Run(GitCommand.Fetch, FakeGitRule.NotPossible, NextMergeResult, cancellationToken);

    public Task AbortAsync(CancellationToken cancellationToken) =>
        Run(GitCommand.MergeAbort, FakeGitRule.NotNeeded, () => true, cancellationToken);

    public Task<GitLocalMergeCheck> CheckLocalMergeAsync(string baseBranch, string branch, CancellationToken cancellationToken) =>
        Run(GitCommand.RevList, FakeGitRule.NotNeeded, () =>
        {
            State.LocalMergeBases.Enqueue(baseBranch);
            return new GitLocalMergeCheck(GitLocalMergeBlocker.None, 0);
        }, cancellationToken);

    public Task PushAsync(GitPushRequest request, CancellationToken cancellationToken) =>
        Run(GitCommand.Push, FakeGitRule.NotPossible, () => true, cancellationToken);

    public Task PushDeleteAsync(string remote, string branch, CancellationToken cancellationToken) =>
        Run(GitCommand.PushDelete, FakeGitRule.NotPossible, () => true, cancellationToken);

    Task<IReadOnlyList<GitWorktree>> IGitWorktrees.ListAsync(CancellationToken cancellationToken) =>
        Run<IReadOnlyList<GitWorktree>>(GitCommand.WorktreeList, FakeGitRule.NotNeeded,
            () => State.Worktrees.TryGetValue(Path, out var worktrees) ? [.. worktrees] : [], cancellationToken);

    public Task<GitWorktree> AddAsync(GitWorktreeAdd request, CancellationToken cancellationToken) =>
        Run(GitCommand.WorktreeAdd, FakeGitRule.SupportedWithFinalize, () =>
        {
            var branches = BranchesOf();
            if (branches.ContainsKey(request.Branch))
            {
                throw new GitBranchExistsException(request.Branch);
            }

            var head = branches.GetValueOrDefault(request.StartPoint) ?? FakeGitState.NewSha();
            branches[request.Branch] = head;
            var locked = journal is not null;
            var worktree = new GitWorktree(request.Path, head, request.Branch, false, false, false, locked, locked ? "laneforge: adding" : null);
            WorktreesOf().Add(worktree);
            return worktree;
        }, cancellationToken);

    public Task RemoveAsync(string path, bool force, CancellationToken cancellationToken) =>
        Run(GitCommand.WorktreeRemove, FakeGitRule.NotPossible, () => WorktreesOf().RemoveAll(worktree => worktree.Path == path), cancellationToken);

    public Task PruneAsync(CancellationToken cancellationToken) =>
        Run(GitCommand.WorktreePrune, FakeGitRule.NotNeeded, () => true, cancellationToken);

    Task<IReadOnlyList<GitBranch>> IGitBranches.ListAsync(CancellationToken cancellationToken) =>
        Run<IReadOnlyList<GitBranch>>(GitCommand.ForEachRef, FakeGitRule.NotNeeded,
            () => [.. BranchesOf().Select(branch => new GitBranch(branch.Key, branch.Value))], cancellationToken);

    public Task<string?> CurrentAsync(CancellationToken cancellationToken) =>
        Run(GitCommand.BranchShowCurrent, FakeGitRule.NotNeeded, () => State.CurrentBranches.GetValueOrDefault(Path), cancellationToken);

    public Task<string?> HeadAsync(string branch, CancellationToken cancellationToken) =>
        Run(GitCommand.RevParse, FakeGitRule.NotNeeded, () => BranchHead(branch), cancellationToken);

    public Task<string?> ForkPointAsync(string branch, CancellationToken cancellationToken) =>
        Run<string?>(GitCommand.Reflog, FakeGitRule.NotNeeded, () => null, cancellationToken);

    public Task<bool> ExistsOnRemoteAsync(string remote, string branch, CancellationToken cancellationToken) =>
        Run(GitCommand.ForEachRef, FakeGitRule.NotNeeded,
            () => State.RemoteBranches.TryGetValue(Path, out var remoteBranches) && remoteBranches.Contains($"{remote}/{branch}"), cancellationToken);

    public Task CreateAsync(string branch, string startPoint, CancellationToken cancellationToken) =>
        Run(GitCommand.UpdateRef, FakeGitRule.SupportedWithFinalize, () =>
        {
            var branches = BranchesOf();
            if (branches.ContainsKey(branch))
            {
                throw new GitBranchExistsException(branch);
            }

            branches[branch] = branches.GetValueOrDefault(startPoint) ?? FakeGitState.NewSha();
            return true;
        }, cancellationToken);

    public Task DeleteAsync(string branch, bool force, CancellationToken cancellationToken) =>
        Run(GitCommand.BranchDelete, FakeGitRule.NotPossible, () => BranchesOf().Remove(branch), cancellationToken);

    Task<IReadOnlyList<GitStashEntry>> IGitStash.ListAsync(bool includeFiles, CancellationToken cancellationToken) =>
        Run<IReadOnlyList<GitStashEntry>>(GitCommand.StashList, FakeGitRule.NotNeeded,
            () => State.Stashes.TryGetValue(Path, out var stashes) ? [.. stashes] : [], cancellationToken);

    public Task<IReadOnlyList<GitFileChange>> FilesAsync(string stashCommit, CancellationToken cancellationToken) =>
        Run<IReadOnlyList<GitFileChange>>(GitCommand.StashShow, FakeGitRule.NotNeeded, () => [], cancellationToken);

    Task IGitStash.PushAsync(string message, CancellationToken cancellationToken) =>
        Run(GitCommand.StashPush, FakeGitRule.Supported, () =>
        {
            if (!State.Stashes.TryGetValue(Path, out var stashes))
            {
                stashes = [];
                State.Stashes[Path] = stashes;
            }

            var reference = $"stash@{{{stashes.Count}}}";
            stashes.Insert(0, new GitStashEntry(reference, FakeGitState.NewSha(), State.CurrentBranches.GetValueOrDefault(Path), message, DateTimeOffset.UtcNow, []));
            return true;
        }, cancellationToken);

    public Task<string?> UrlAsync(string remote, CancellationToken cancellationToken) =>
        Run(GitCommand.RemoteGetUrl, FakeGitRule.NotNeeded, () => State.RemoteUrls.GetValueOrDefault(Path), cancellationToken);

    public Task<string?> DefaultBranchAsync(string remote, CancellationToken cancellationToken) =>
        Run(GitCommand.SymbolicRef, FakeGitRule.NotNeeded, () => State.BaseBranches.GetValueOrDefault(Path), cancellationToken);

    public Task FetchAsync(string remote, CancellationToken cancellationToken) =>
        Run(GitCommand.Fetch, FakeGitRule.NotNeeded, () => true, cancellationToken);

    private Task<T> Run<T>(GitCommand command, FakeGitRule rule, Func<T> step, CancellationToken cancellationToken) =>
        git.RunAsync(Path, command, rule, journal, step, cancellationToken);

    private GitMergeResult NextMergeResult() =>
        State.MergeResults.TryDequeue(out var result) ? result : new GitMergeResult(GitMergeOutcome.Merged, [], FakeGitState.NewSha());

    private GitStatus CleanStatus() =>
        new(State.CurrentBranches.GetValueOrDefault(Path), BranchHead(State.CurrentBranches.GetValueOrDefault(Path) ?? string.Empty),
            null, null, null, [], GitOperationKind.None, [], false, []);

    private string? BranchHead(string branch) =>
        State.Branches.TryGetValue(Path, out var branches) ? branches.GetValueOrDefault(branch) : null;

    private Dictionary<string, string> BranchesOf()
    {
        if (!State.Branches.TryGetValue(Path, out var branches))
        {
            branches = new Dictionary<string, string>(StringComparer.Ordinal);
            State.Branches[Path] = branches;
        }

        return branches;
    }

    private List<GitWorktree> WorktreesOf()
    {
        if (!State.Worktrees.TryGetValue(Path, out var worktrees))
        {
            worktrees = [];
            State.Worktrees[Path] = worktrees;
        }

        return worktrees;
    }
}
