namespace Laneforge.Core.Git;

[SingletonService(typeof(IGitWorktreeManager))]
internal sealed class GitWorktreeManager(IGitCommandRunner git, IGitPlatformProfile platform, IPathRules pathRules)
    : IGitWorktreeManager
{
    public async Task<string> CreateAsync(
        string repositoryPath,
        string worktreePath,
        string branch,
        string startPoint,
        CancellationToken cancellationToken)
    {
        var parentPath = Path.GetDirectoryName(Path.GetFullPath(worktreePath));
        if (parentPath is not null)
        {
            Directory.CreateDirectory(parentPath);
        }

        await git.RunAsync(
            repositoryPath,
            ["worktree", "add", "--quiet", "-b", branch, worktreePath, startPoint],
            cancellationToken);

        var output = await git.RunAsync(worktreePath, ["rev-parse", "--show-toplevel"], cancellationToken);
        return pathRules.Normalize(output.Trim());
    }

    public async Task RemoveAsync(
        string repositoryPath,
        string worktreePath,
        bool force,
        CancellationToken cancellationToken)
    {
        string[] arguments = force ? ["worktree", "remove", "--force", worktreePath] : ["worktree", "remove", worktreePath];
        foreach (var delay in platform.WorktreeRemoveRetryDelays)
        {
            try
            {
                await git.RunAsync(repositoryPath, arguments, cancellationToken);
                return;
            }
            catch (GitCommandException exception) when (IsTransient(exception.StandardError))
            {
                await Task.Delay(delay, cancellationToken);
            }
        }

        await git.RunAsync(repositoryPath, arguments, cancellationToken);
    }

    public Task DeleteBranchAsync(
        string repositoryPath,
        string branch,
        bool force,
        CancellationToken cancellationToken) =>
        git.RunAsync(repositoryPath, ["branch", force ? "-D" : "-d", branch], cancellationToken);

    public Task PruneAsync(string repositoryPath, CancellationToken cancellationToken) =>
        git.RunAsync(repositoryPath, ["worktree", "prune"], cancellationToken);

    internal static bool IsTransient(string standardError) =>
        !standardError.Contains("contains modified or untracked files", StringComparison.OrdinalIgnoreCase)
        && !standardError.Contains("is not a working tree", StringComparison.OrdinalIgnoreCase)
        && !standardError.Contains("is locked", StringComparison.OrdinalIgnoreCase);
}
