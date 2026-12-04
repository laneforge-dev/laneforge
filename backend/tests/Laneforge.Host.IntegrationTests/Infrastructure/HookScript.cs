using System.Diagnostics;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal static class HookScript
{
    public static string Path { get; } = Find("plugins", "claude-code", "laneforge", "scripts", "laneforge-hook.sh");

    public static string CodexPath { get; } = Find("plugins", "codex", "laneforge", "scripts", "laneforge-codex-hook.sh");

    public static Task<(int ExitCode, string Output, string Error)> RunAsync(
        string hookEvent,
        string input,
        IReadOnlyDictionary<string, string> environment,
        CancellationToken cancellationToken) =>
        RunAsync(Path, hookEvent, input, environment, cancellationToken);

    public static Task<(int ExitCode, string Output, string Error)> RunCodexAsync(
        string hookEvent,
        string input,
        IReadOnlyDictionary<string, string> environment,
        CancellationToken cancellationToken) =>
        RunAsync(CodexPath, hookEvent, input, environment, cancellationToken);

    private static async Task<(int ExitCode, string Output, string Error)> RunAsync(
        string path,
        string hookEvent,
        string input,
        IReadOnlyDictionary<string, string> environment,
        CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo("/bin/sh")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add(path);
        startInfo.ArgumentList.Add(hookEvent);
        foreach (var (key, value) in environment)
        {
            startInfo.Environment[key] = value;
        }

        using var process = Process.Start(startInfo)!;
        await process.StandardInput.WriteAsync(input);
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        return (process.ExitCode, await output, await error);
    }

    private static string Find(params string[] parts)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = System.IO.Path.Combine([directory.FullName, .. parts]);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException($"The Laneforge hook script {parts[^1]} was not found above the test output folder.");
    }
}
