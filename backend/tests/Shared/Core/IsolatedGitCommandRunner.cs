using Laneforge.Core.Abstraction.Git;
using Laneforge.Core.Git.Models;
using Laneforge.Testing.Git;

namespace Laneforge.Tests.Shared;

internal sealed class IsolatedGitCommandRunner(IGitCommandRunner inner) : IGitCommandRunner
{
    public static IReadOnlyDictionary<string, string> Environment => GitTestEnvironment.Variables;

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
