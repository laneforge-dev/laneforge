namespace Laneforge.Git.GitHub;

[SingletonService]
internal sealed class GitHubReadinessCheck
{
    private readonly GitHubProcess _process;
    private readonly GitHubExecutable _executable;
    private readonly IRuntimeCache<string, GitHubInstallation> _cache;
    private readonly Lock _gate = new();
    private string? _lastKey;

    public GitHubReadinessCheck(GitHubProcess process, GitHubExecutable executable, IRuntimeFactory runtime)
    {
        _process = process;
        _executable = executable;
        _cache = runtime.CreateCache<string, GitHubInstallation>(
            new RuntimeCacheOptions("github-readiness") { Lifetime = TimeSpan.FromMinutes(5), MaxEntries = 4 },
            StringComparer.Ordinal);
    }

    public async Task<GitHubInstallation> InspectAsync(string? executablePath, CancellationToken cancellationToken)
    {
        var key = string.IsNullOrWhiteSpace(executablePath) ? string.Empty : executablePath;
        lock (_gate)
        {
            if (_lastKey is not null && !string.Equals(_lastKey, key, StringComparison.Ordinal))
            {
                _cache.Clear();
                _executable.Invalidate();
            }

            _lastKey = key;
        }

        return await _cache.GetOrCreateAsync(key, this, static (path, self, token) => self.ProbeAsync(path, token), cancellationToken);
    }

    public void Forget(string? executablePath) =>
        _cache.Invalidate(string.IsNullOrWhiteSpace(executablePath) ? string.Empty : executablePath);

    private async Task<GitHubInstallation> ProbeAsync(string key, CancellationToken cancellationToken)
    {
        var lookup = await _executable.FindAsync(key.Length == 0 ? null : key, cancellationToken);
        if (lookup.Path is not { } gh)
        {
            return new GitHubInstallation(false, null, false, null);
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        try
        {
            string? version;
            using (var output = await _process.RunAsync(GhCommand.Version, gh, home, GitHubAuth.VersionArguments, ReadOnlyMemory<byte>.Empty, cancellationToken))
            {
                version = output.ExitCode == 0 ? VersionNumbers.Find(output.Span) : null;
            }

            using var status = await _process.RunAsync(GhCommand.AuthStatus, gh, home, GitHubAuth.StatusArguments, ReadOnlyMemory<byte>.Empty, cancellationToken);
            var signedIn = status.ExitCode == 0;
            var account = signedIn ? GitHubAccountParser.Find(GitText.Decode(status.Span)) ?? GitHubAccountParser.Find(status.StandardError) : null;
            return new GitHubInstallation(true, version, signedIn, account);
        }
        catch (GitHubUnavailableException)
        {
            return new GitHubInstallation(false, null, false, null);
        }
    }
}
