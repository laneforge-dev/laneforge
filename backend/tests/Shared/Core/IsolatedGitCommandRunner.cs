using Laneforge.Core.Abstraction.Git;
using Laneforge.Core.Git.Models;

namespace Laneforge.Tests.Shared;

internal sealed class IsolatedGitCommandRunner(IGitCommandRunner inner) : IGitCommandRunner
{
    public static readonly IReadOnlyDictionary<string, string> Environment = new Dictionary<string, string>
    {
        ["GIT_CONFIG_GLOBAL"] = "/dev/null",
        ["GIT_CONFIG_NOSYSTEM"] = "1",
        ["GIT_AUTHOR_NAME"] = "Laneforge Test",
        ["GIT_AUTHOR_EMAIL"] = "test@laneforge.dev",
        ["GIT_COMMITTER_NAME"] = "Laneforge Test",
        ["GIT_COMMITTER_EMAIL"] = "test@laneforge.dev"
    };

    public Task<string> RunAsync(string workingDirectory, IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
        RunAsync(workingDirectory, arguments, [0], cancellationToken);

    public async Task<string> RunAsync(
        string workingDirectory,
        IReadOnlyList<string> arguments,
        IReadOnlyCollection<int> acceptedExitCodes,
        CancellationToken cancellationToken)
    {
        var result = await ExecuteAsync(workingDirectory, arguments, null, cancellationToken);
        if (!acceptedExitCodes.Contains(result.ExitCode))
        {
            throw new Laneforge.Core.Git.GitCommandException(string.Join(' ', arguments), result.ExitCode, result.StandardError);
        }

        return result.StandardOutput;
    }

    public Task<GitCommandResult> ExecuteAsync(
        string workingDirectory,
        IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string>? environment,
        CancellationToken cancellationToken)
    {
        var merged = new Dictionary<string, string>(Environment);
        foreach (var (name, value) in environment ?? new Dictionary<string, string>())
        {
            merged[name] = value;
        }

        return inner.ExecuteAsync(workingDirectory, arguments, merged, cancellationToken);
    }
}
