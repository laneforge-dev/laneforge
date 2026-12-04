namespace Laneforge.Core.Abstraction.Git;

internal interface IGitCommandRunner
{
    Task<string> RunAsync(
        string workingDirectory,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken);

    Task<string> RunAsync(
        string workingDirectory,
        IReadOnlyList<string> arguments,
        IReadOnlyCollection<int> acceptedExitCodes,
        CancellationToken cancellationToken);
}
