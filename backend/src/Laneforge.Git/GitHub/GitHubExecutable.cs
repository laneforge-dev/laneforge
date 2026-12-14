namespace Laneforge.Git.GitHub;

[SingletonService]
internal sealed class GitHubExecutable(IExecutableLocator locator, IGitPlatform platform)
{
    public const string Name = "gh";

    public async Task<ExecutableLookup> FindAsync(string? executablePath, CancellationToken cancellationToken) =>
        await locator.FindAsync(
            new ExecutableQuery(Name)
            {
                ConfiguredPath = string.IsNullOrWhiteSpace(executablePath) ? null : executablePath,
                KnownDirectories = platform.GitHubKnownDirectories
            },
            cancellationToken);

    public void Invalidate() => locator.Invalidate(Name);
}
