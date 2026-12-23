using Laneforge.Git.Runtime;

namespace Laneforge.Git.GitHub;

[SingletonService]
internal sealed class GitHubReadinessCheck(GitHubProcess process, GitHubExecutable executable, IRuntimeCaches caches)
{
    private readonly Lock _gate = new();
    private GitHubReadinessKey? _lastKey;

    public async Task<GitHubInstallation> InspectAsync(string? executablePath, CancellationToken cancellationToken)
    {
        var key = Key(executablePath);
        lock (_gate)
        {
            if (_lastKey is { } last && last != key)
            {
                caches.Clear<GitHubReadinessKey>();
                executable.Invalidate();
            }

            _lastKey = key;
        }

        return await caches.GetOrCreateAsync(key, this, static (current, self, token) => self.ProbeAsync(current.ExecutablePath, token), cancellationToken);
    }

    public void Forget(string? executablePath) => caches.Invalidate(Key(executablePath));

    private static GitHubReadinessKey Key(string? executablePath) => new(string.IsNullOrWhiteSpace(executablePath) ? string.Empty : executablePath);

    private async Task<GitHubInstallation> ProbeAsync(string configuredPath, CancellationToken cancellationToken)
    {
        var lookup = await executable.FindAsync(configuredPath.Length == 0 ? null : configuredPath, cancellationToken);
        if (lookup.Path is not { } gh)
        {
            return new GitHubInstallation(false, null, false, null);
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        try
        {
            string? version;
            using (var output = await process.RunAsync(GhCommand.Version, gh, home, GitHubAuth.VersionArguments, ReadOnlyMemory<byte>.Empty, cancellationToken))
            {
                version = output.ExitCode == 0 ? VersionNumbers.Find(output.Span) : null;
            }

            using var status = await process.RunAsync(GhCommand.AuthStatus, gh, home, GitHubAuth.StatusArguments, ReadOnlyMemory<byte>.Empty, cancellationToken);
            var signedIn = GitHubAuth.IsSignedInOrUnanswered(status);
            var account = signedIn ? GitHubAccountParser.Find(GitText.Decode(status.Span)) ?? GitHubAccountParser.Find(status.StandardError) : null;
            return new GitHubInstallation(true, version, signedIn, account);
        }
        catch (GitHubUnavailableException)
        {
            return new GitHubInstallation(false, null, false, null);
        }
    }
}
