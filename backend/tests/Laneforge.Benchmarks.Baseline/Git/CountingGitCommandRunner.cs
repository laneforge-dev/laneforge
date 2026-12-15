using Laneforge.Core.Abstraction.Git;
using Laneforge.Core.Git.Models;

namespace Laneforge.Benchmarks.Baseline.Git;

internal sealed class CountingGitCommandRunner(IGitCommandRunner inner) : IGitCommandRunner
{
    private int _count;

    public int Count => Volatile.Read(ref _count);

    public bool Counting { get; set; }

    public Task<string> RunAsync(string workingDirectory, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        Track();
        return inner.RunAsync(workingDirectory, arguments, cancellationToken);
    }

    public Task<string> RunAsync(
        string workingDirectory,
        IReadOnlyList<string> arguments,
        IReadOnlyCollection<int> acceptedExitCodes,
        CancellationToken cancellationToken)
    {
        Track();
        return inner.RunAsync(workingDirectory, arguments, acceptedExitCodes, cancellationToken);
    }

    public Task<GitCommandResult> ExecuteAsync(
        string workingDirectory,
        IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string>? environment,
        CancellationToken cancellationToken)
    {
        Track();
        return inner.ExecuteAsync(workingDirectory, arguments, environment, cancellationToken);
    }

    private void Track()
    {
        if (Counting)
        {
            Interlocked.Increment(ref _count);
        }
    }
}
