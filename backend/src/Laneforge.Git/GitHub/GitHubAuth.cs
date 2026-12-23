namespace Laneforge.Git.GitHub;

internal sealed class GitHubAuth(GitHubProcess process, GitHubExecutable executable, GitContext git, string? executablePath) : IGitHubAuth
{
    public const string Host = "github.com";

    public static readonly string[] VersionArguments = ["--version"];

    public static readonly string[] StatusArguments = ["auth", "status", "--hostname", Host];

    public async Task<GitHubAccess> StatusAsync(CancellationToken cancellationToken)
    {
        var origin = await OriginAsync(cancellationToken);
        if (origin is null || !origin.Contains(Host, StringComparison.OrdinalIgnoreCase))
        {
            return new GitHubAccess(GitHubAvailability.NoGitHubRemote, null, null, GitHubErrors.NoGitHubRemoteMessage);
        }

        var lookup = await executable.FindAsync(executablePath, cancellationToken);
        if (lookup.Path is not { } gh)
        {
            return new GitHubAccess(GitHubAvailability.CliMissing, null, null, GitHubErrors.CliMissingMessage);
        }

        try
        {
            string? version;
            using (var output = await process.RunAsync(GhCommand.Version, gh, git.Path, VersionArguments, ReadOnlyMemory<byte>.Empty, cancellationToken))
            {
                version = output.ExitCode == 0 ? VersionNumbers.Find(output.Span) : null;
            }

            using var status = await process.RunAsync(GhCommand.AuthStatus, gh, git.Path, StatusArguments, ReadOnlyMemory<byte>.Empty, cancellationToken);
            return IsSignedInOrUnanswered(status)
                ? new GitHubAccess(GitHubAvailability.Available, gh, version, null)
                : new GitHubAccess(GitHubAvailability.SignedOut, gh, version, GitHubErrors.SignedOutMessage);
        }
        catch (GitHubUnavailableException exception)
        {
            return exception.Access;
        }
    }

    public static bool IsSignedInOrUnanswered(GitOutput status) => status.ExitCode == 0 || status.TimedOut;

    private async Task<string?> OriginAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await GitRemoteCommands.UrlAsync(git, "origin", cancellationToken);
        }
        catch (NotAGitRepositoryException)
        {
            return null;
        }
    }
}
