namespace Laneforge.Core.Git;

internal sealed class GitCommandException(string arguments, int exitCode, string standardError)
    : Exception($"'git {arguments}' failed with exit code {exitCode}: {standardError.Trim()}")
{
    public int ExitCode { get; } = exitCode;

    public string StandardError { get; } = standardError;
}
