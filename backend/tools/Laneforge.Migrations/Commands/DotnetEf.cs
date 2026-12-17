using System.Diagnostics;

namespace Laneforge.Migrations.Commands;

internal static class DotnetEf
{
    internal static string RepositoryRoot { get; } = FindRepositoryRoot();

    internal static string ProjectPath { get; } = Path.Combine(
        RepositoryRoot,
        "backend",
        "tools",
        "Laneforge.Migrations",
        "Laneforge.Migrations.csproj");

    internal static async Task<DotnetEfResult> RunAsync(
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = RepositoryRoot,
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
        startInfo.ArgumentList.Add(ProjectPath);
        startInfo.ArgumentList.Add("--startup-project");
        startInfo.ArgumentList.Add(ProjectPath);

        using var process = Process.Start(startInfo)
                            ?? throw new InvalidOperationException("Failed to start dotnet ef.");
        var standardOutput = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var standardError = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        return new DotnetEfResult(process.ExitCode, await standardOutput, await standardError);
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "backend", "Laneforge.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("Could not locate the Laneforge repository root.");
    }
}

internal sealed record DotnetEfResult(int ExitCode, string StandardOutput, string StandardError);
