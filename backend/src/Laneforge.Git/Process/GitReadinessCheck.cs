namespace Laneforge.Git.Process;

[SingletonService]
internal sealed class GitReadinessCheck(GitExecutable executable, IProcessRunner runner, GitEnvironment environment, GitVersionParser versionParser, IOptions<GitOptions> options)
{

    public static readonly Version MinimumVersion = new(2, 38);

    public static GitInstallation NotFound(string? path) =>
        new(GitReadiness.NotFound, path, null, MinimumVersion, GitReadinessMessages.NotFound);

    public async Task<GitInstallation> InspectAsync(CancellationToken cancellationToken)
    {
        executable.Invalidate();
        if ((await executable.FindAsync(cancellationToken)).Path is not { } path)
        {
            return NotFound(null);
        }

        Version? version;
        try
        {
            using var result = await runner.RunAsync(
                new ProcessRequest(path, ["--version"]) { Environment = environment.Variables, Timeout = options.Value.ProbeTimeout, RawOutput = true },
                cancellationToken);
            version = result.TimedOut ? null : versionParser.Parse(result.Output.WrittenSpan, new GitParseContext(result.ExitCode));
        }
        catch (ProcessStartException)
        {
            version = null;
        }

        if (version is null)
        {
            return NotFound(path);
        }

        return version < MinimumVersion
            ? new GitInstallation(GitReadiness.TooOld, path, version, MinimumVersion, GitReadinessMessages.TooOld(version, MinimumVersion))
            : new GitInstallation(GitReadiness.Ready, path, version, MinimumVersion, GitReadinessMessages.Ready(version));
    }
}
