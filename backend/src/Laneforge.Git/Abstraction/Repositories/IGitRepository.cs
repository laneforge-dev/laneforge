namespace Laneforge.Git.Abstraction.Repositories;

public interface IGitRepository
{
    string Path { get; }
    IGitWorktrees Worktree { get; }
    IGitBranches Branch { get; }
    IGitStash Stash { get; }
    IGitRemotes Remote { get; }

    Task<string?> TopLevelAsync(CancellationToken cancellationToken);
    Task<GitRepositorySummary> SummaryAsync(CancellationToken cancellationToken);
    Task<GitStatus> StatusAsync(GitStatusOptions options, CancellationToken cancellationToken);

    Task<IReadOnlyList<GitFileChange>> ChangesAsync(GitDiffRange range, CancellationToken cancellationToken);
    Task<IReadOnlyList<GitFileDiff>> DiffAsync(GitDiffRange range, CancellationToken cancellationToken);
    Task<IReadOnlyList<GitCommit>> LogAsync(GitLogRange range, CancellationToken cancellationToken);
    Task<GitFileContent?> ShowAsync(string revision, string path, GitShowOptions options, CancellationToken cancellationToken);
    Task<GitFilePair> ShowPairAsync(string baseRevision, string headRevision, string path, GitShowOptions options, CancellationToken cancellationToken);

    Task<string?> RevParseAsync(string revision, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>?> ParentsAsync(string commit, CancellationToken cancellationToken);
    Task<string?> MergeBaseAsync(string first, string second, CancellationToken cancellationToken);
    Task<GitDivergence> DivergenceAsync(string baseRevision, string headRevision, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> RevertedCommitsAsync(string fork, string baseRevision, CancellationToken cancellationToken);

    Task<GitCommitted> CommitAsync(GitCommitRequest request, CancellationToken cancellationToken);
    Task RestoreAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken);
    Task<GitMergePreflight> PreflightMergeAsync(string target, CancellationToken cancellationToken);
    Task<GitMergeResult> MergeAsync(GitMergeRequest request, CancellationToken cancellationToken);
    Task<GitMergeResult> PullAsync(CancellationToken cancellationToken);
    Task AbortAsync(CancellationToken cancellationToken);
    Task<GitLocalMergeCheck> CheckLocalMergeAsync(string baseBranch, string branch, CancellationToken cancellationToken);
    Task PushAsync(GitPushRequest request, CancellationToken cancellationToken);
    Task PushDeleteAsync(string remote, string branch, CancellationToken cancellationToken);
}
