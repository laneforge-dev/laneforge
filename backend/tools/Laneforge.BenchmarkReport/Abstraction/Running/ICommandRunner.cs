namespace Laneforge.BenchmarkReport.Abstraction.Running;

internal interface ICommandRunner
{
    Task<string> CaptureAsync(string fileName, IReadOnlyList<string> arguments, string workingDirectory, CancellationToken cancellationToken);

    Task RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        string workingDirectory,
        IReadOnlyDictionary<string, string> environment,
        CancellationToken cancellationToken);
}
