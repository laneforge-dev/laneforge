using System.Diagnostics;
using Laneforge.BenchmarkReport.Abstraction.Running;
using Laneforge.BenchmarkReport.Reports;

namespace Laneforge.BenchmarkReport.Running;

[SingletonService(typeof(ICommandRunner))]
internal sealed class CommandRunner : ICommandRunner
{
    public async Task<string> CaptureAsync(string fileName, IReadOnlyList<string> arguments, string workingDirectory, CancellationToken cancellationToken)
    {
        using var process = Start(fileName, arguments, workingDirectory, new Dictionary<string, string>(StringComparer.Ordinal), redirect: true);
        var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        if (process.ExitCode != 0)
        {
            throw new ReportException($"{fileName} {string.Join(' ', arguments)} failed with exit code {process.ExitCode}: {await error}");
        }

        return await output;
    }

    public async Task RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        string workingDirectory,
        IReadOnlyDictionary<string, string> environment,
        CancellationToken cancellationToken)
    {
        using var process = Start(fileName, arguments, workingDirectory, environment, redirect: false);
        await process.WaitForExitAsync(cancellationToken);
        if (process.ExitCode != 0)
        {
            throw new ReportException($"{fileName} {string.Join(' ', arguments)} failed with exit code {process.ExitCode}");
        }
    }

    private static Process Start(string fileName, IReadOnlyList<string> arguments, string workingDirectory, IReadOnlyDictionary<string, string> environment, bool redirect)
    {
        var info = new ProcessStartInfo(fileName)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = redirect,
            RedirectStandardError = redirect,
            UseShellExecute = false
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        foreach (var pair in environment)
        {
            info.Environment[pair.Key] = pair.Value;
        }

        return Process.Start(info) ?? throw new ReportException($"{fileName} did not start");
    }
}
