using System.Diagnostics;
using Laneforge.Migrations.Abstraction.Ef;
using Laneforge.Migrations.Paths;

namespace Laneforge.Migrations.Ef;

[SingletonService(typeof(IDotnetEf))]
internal sealed class DotnetEf(IRepositoryRootLocator repository) : IDotnetEf
{
    public async Task<DotnetEfResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var paths = new MigrationsPaths(repository.Find());
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = paths.Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add("ef");
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        startInfo.ArgumentList.Add("--project");
        startInfo.ArgumentList.Add(paths.Project);
        startInfo.ArgumentList.Add("--startup-project");
        startInfo.ArgumentList.Add(paths.Project);

        using var process = Process.Start(startInfo)
                            ?? throw new DotnetEfFailedException("Failed to start dotnet ef.");
        var standardOutput = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var standardError = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        return new DotnetEfResult(process.ExitCode, await standardOutput, await standardError);
    }
}
