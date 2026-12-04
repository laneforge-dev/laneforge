using System.Diagnostics;
using System.Runtime.Versioning;

namespace Laneforge.Core.Agents.Common.ExecutableSearch;

[SingletonService(typeof(IExecutableSearch))]
[UnsupportedOSPlatform("windows")]
internal sealed class UnixExecutableSearch : IExecutableSearch
{
    private const string LoginShell = "/bin/zsh";

    public string? Find(string executableName) =>
        FindInKnownFolders(executableName)
        ?? FindThroughLoginShell(executableName, LoginShell, TimeSpan.FromSeconds(5));

    private static string? FindInKnownFolders(string executableName)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        IEnumerable<string> folders =
        [
            .. (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries),
            Path.Combine(home, ".local", "bin"),
            Path.Combine(home, ".claude", "local"),
            "/opt/homebrew/bin",
            "/usr/local/bin"
        ];

        return folders
            .Select(folder => Path.Combine(folder, executableName))
            .Concat(KnownApplicationPaths(executableName, home))
            .FirstOrDefault(File.Exists);
    }

    internal static IEnumerable<string> KnownApplicationPaths(string executableName, string home)
    {
        if (!OperatingSystem.IsMacOS() || !string.Equals(executableName, "codex", StringComparison.Ordinal))
        {
            return [];
        }

        const string relativePath = "ChatGPT.app/Contents/Resources/codex-cli/CodexCLI.app/Contents/MacOS/codex";
        return
        [
            Path.Combine("/Applications", relativePath),
            Path.Combine(home, "Applications", relativePath)
        ];
    }

    internal static string? FindThroughLoginShell(string executableName, string shellPath, TimeSpan timeout)
    {
        try
        {
            var startInfo = new ProcessStartInfo(shellPath)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
                UseShellExecute = false
            };
            startInfo.ArgumentList.Add("-lc");
            startInfo.ArgumentList.Add($"command -v {executableName}");

            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return null;
            }

            process.StandardInput.Close();
            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
            using var timeoutSource = new CancellationTokenSource(timeout);
            try
            {
                process.WaitForExitAsync(timeoutSource.Token).GetAwaiter().GetResult();
            }
            catch (OperationCanceledException)
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }

                return null;
            }

            Task.WhenAll(outputTask, errorTask).GetAwaiter().GetResult();
            var output = outputTask.Result.Trim();
            return process.ExitCode == 0 && File.Exists(output) ? output : null;
        }
        catch (Exception exception) when (exception is IOException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return null;
        }
    }
}
