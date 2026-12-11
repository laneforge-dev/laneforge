namespace Laneforge.Core.Abstraction.Git;

internal interface IGitRepositoryReader
{
    Task<string?> FindWorktreeRootAsync(string path, CancellationToken cancellationToken);

    Task<IReadOnlyList<GitWorktree>> GetWorktreesAsync(string repositoryPath, CancellationToken cancellationToken);

    Task<IReadOnlyList<GitBranch>> GetLocalBranchesAsync(string repositoryPath, CancellationToken cancellationToken);

    Task<string?> FindBranchCommitAsync(string repositoryPath, string branch, CancellationToken cancellationToken);

    Task<string?> GetCurrentBranchAsync(string repositoryPath, CancellationToken cancellationToken);

    Task<string?> FindRemoteDefaultBranchAsync(string repositoryPath, CancellationToken cancellationToken);

    Task<DateTimeOffset?> GetLastCommitDateAsync(string repositoryPath, CancellationToken cancellationToken);

    Task<IReadOnlyList<GitFileChange>> GetCommittedChangesAsync(
        string repositoryPath,
        string baseCommit,
        string laneCommit,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<GitFileDiff>> GetDiffAsync(
        string workingDirectory,
        string revision,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<GitFileChange>> GetUncommittedChangesAsync(string worktreePath, CancellationToken cancellationToken);

    Task<IReadOnlyList<GitCommitSummary>> GetCommitsAsync(
        string repositoryPath,
        string baseCommit,
        string laneCommit,
        int limit,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<GitStashEntry>> GetStashesAsync(string repositoryPath, CancellationToken cancellationToken);

    Task<string> GetMergeBaseAsync(
        string repositoryPath,
        string baseCommit,
        string laneCommit,
        CancellationToken cancellationToken);

    Task<string?> ReadFileAtCommitAsync(
        string repositoryPath,
        string commit,
        string path,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<string>?> GetCommitParentsAsync(
        string repositoryPath,
        string commit,
        CancellationToken cancellationToken);

    Task<string?> FindBranchForkAsync(string repositoryPath, string branch, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> GetRevertedCommitsAsync(
        string repositoryPath,
        string fork,
        string baseCommit,
        CancellationToken cancellationToken);

    Task<(int Behind, int Ahead)> CountDivergenceAsync(
        string repositoryPath,
        string baseCommit,
        string laneCommit,
        CancellationToken cancellationToken);
}
