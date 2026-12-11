namespace Laneforge.Core.Abstraction.Git;

internal interface IGitWorkspace
{
    Task<GitWorkspaceStatus> GetStatusAsync(string worktreePath, string baseBranch, CancellationToken cancellationToken);

    Task<GitOperationResult> CommitAsync(
        string worktreePath,
        string message,
        IReadOnlyList<string> paths,
        CancellationToken cancellationToken);

    Task<GitOperationResult> DiscardAsync(string worktreePath, IReadOnlyList<string> paths, CancellationToken cancellationToken);

    Task<GitOperationResult> PushAsync(string worktreePath, string branch, CancellationToken cancellationToken);

    Task<GitOperationResult> PullAsync(string worktreePath, bool keepConflicts, CancellationToken cancellationToken);

    Task<GitOperationResult> MergeAsync(
        string worktreePath,
        string revision,
        bool keepConflicts,
        CancellationToken cancellationToken);

    Task<GitOperationResult> ContinueAsync(string worktreePath, CancellationToken cancellationToken);

    Task<GitOperationResult> AbortAsync(string worktreePath, CancellationToken cancellationToken);

    Task<string?> FindLocalMergeBlockerAsync(
        string checkoutPath,
        string baseBranch,
        string branch,
        CancellationToken cancellationToken);

    Task<GitOperationResult> MergeIntoCheckoutAsync(
        string checkoutPath,
        string baseBranch,
        string branch,
        CancellationToken cancellationToken);
}
