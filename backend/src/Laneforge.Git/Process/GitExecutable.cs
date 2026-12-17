namespace Laneforge.Git.Process;

[SingletonService]
internal sealed class GitExecutable(IExecutableLocator locator, IGitPlatform platform, IOptions<GitOptions> options)
{
    public const string Name = "git";

    private readonly ExecutableQuery _query = new(Name)
    {
        ConfiguredPath = options.Value.ExecutablePath,
        KnownDirectories = platform.KnownDirectories
    };

    public async ValueTask<string> PathAsync(CancellationToken cancellationToken) =>
        (await FindAsync(cancellationToken)).Path ?? throw new GitUnavailableException(GitReadinessCheck.NotFound(null));

    public async Task<ExecutableLookup> FindAsync(CancellationToken cancellationToken)
    {
        var lookup = await locator.FindAsync(_query, cancellationToken);
        if (lookup.Path is not { } path)
        {
            return lookup;
        }

        return XcodeGitShim.Resolve(path) is { } resolved
            ? lookup with { Path = resolved }
            : new ExecutableLookup(null, ExecutableSource.NotFound);
    }

    public void Invalidate() => locator.Invalidate(Name);
}
