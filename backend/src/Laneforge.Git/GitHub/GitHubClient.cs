namespace Laneforge.Git.GitHub;

[SingletonService(typeof(IGitHub))]
internal sealed class GitHubClient(GitHubProcess process, GitHubExecutable executable, GitServices git, GitHubReadinessCheck readiness) : IGitHub
{
    private string? _executablePath;

    public Task<GitHubInstallation> InspectAsync(CancellationToken cancellationToken) =>
        readiness.InspectAsync(Volatile.Read(ref _executablePath), cancellationToken);

    public IGitHubRepository In(string path, string? executablePath = null)
    {
        Volatile.Write(ref _executablePath, executablePath);
        return new GitHubRepository(
            new GitHubAuth(process, executable, new GitContext(git, path, null, false), executablePath),
            new GitHubPr(process, executable, git.BufferPool, path, executablePath),
            new GitHubIssues(process, executable, path, executablePath));
    }
}
