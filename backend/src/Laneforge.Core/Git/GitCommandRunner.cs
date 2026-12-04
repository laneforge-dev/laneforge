using System.Diagnostics;
using System.Text;

namespace Laneforge.Core.Git;

[SingletonService(typeof(IGitCommandRunner))]
internal sealed class GitCommandRunner(IGitPlatformProfile platform) : IGitCommandRunner
{
    private static readonly int[] SuccessExitCodes = [0];

    public Task<string> RunAsync(
        string workingDirectory,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken) =>
        RunAsync(workingDirectory, arguments, SuccessExitCodes, cancellationToken);

    public async Task<string> RunAsync(
        string workingDirectory,
        IReadOnlyList<string> arguments,
        IReadOnlyCollection<int> acceptedExitCodes,
        CancellationToken cancellationToken)
    {
        if (!Directory.Exists(workingDirectory))
        {
            throw new DirectoryNotFoundException($"The folder '{workingDirectory}' does not exist.");
        }

        var startInfo = new ProcessStartInfo("git")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        foreach (var argument in platform.GlobalArguments.Concat(arguments))
        {
            startInfo.ArgumentList.Add(argument);
        }

        startInfo.Environment["GIT_OPTIONAL_LOCKS"] = "0";
        startInfo.Environment["LC_ALL"] = "C";
        startInfo.Environment.Remove("GIT_DIR");
        startInfo.Environment.Remove("GIT_WORK_TREE");
        startInfo.Environment.Remove("GIT_INDEX_FILE");

        using var process = Process.Start(startInfo)
                            ?? throw new InvalidOperationException("The git process could not be started.");

        process.StandardInput.Close();

        var standardOutputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var standardErrorTask = process.StandardError.ReadToEndAsync(cancellationToken);

        try
        {
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        var standardOutput = await standardOutputTask;
        var standardError = await standardErrorTask;

        if (!acceptedExitCodes.Contains(process.ExitCode))
        {
            throw new GitCommandException(string.Join(' ', arguments), process.ExitCode, standardError);
        }

        return standardOutput;
    }
}
