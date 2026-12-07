using System.Diagnostics;
using Laneforge.Core.Agents.UsageLimits;
using Microsoft.Extensions.Logging;

namespace Laneforge.Core.Agents.ClaudeCode;

[SingletonService]
internal sealed partial class ClaudeUsageLimitsReader(
    IAgentProcessLauncher launcher,
    IOptions<ClaudeCodeOptions> options,
    TimeProvider timeProvider,
    ILogger<ClaudeUsageLimitsReader> logger)
{
    internal static readonly IReadOnlyList<string> Arguments =
    [
        "-p", "/usage",
        "--output-format", "stream-json",
        "--verbose",
        "--no-session-persistence",
        "--strict-mcp-config",
        "--setting-sources", "project,local"
    ];

    private static readonly UsageLimitReading Disabled = UsageLimitReading.Failed(
        UsageLimitState.Unavailable,
        "Claude Code reported model usage while reading limits. Laneforge stopped reading Claude limits until it restarts.");

    private volatile bool _disabled;

    public bool IsDisabled => _disabled;

    public async Task<UsageLimitReading> ReadAsync(string executablePath, CancellationToken cancellationToken)
    {
        if (_disabled)
        {
            return Disabled;
        }

        using var requestTimeout = new CancellationTokenSource(options.Value.UsageTimeout, timeProvider);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, requestTimeout.Token);

        Process? process = null;
        try
        {
            var startInfo = launcher.CreateStartInfo(executablePath, WorkingDirectory(), Arguments);
            foreach (var name in startInfo.Environment.Keys.Where(ClaudeCodeAdapter.IsInheritedClaudeVariable).ToArray())
            {
                startInfo.Environment.Remove(name);
            }

            startInfo.Environment["DISABLE_AUTOUPDATER"] = "1";
            process = launcher.Start(startInfo);
            if (process is null)
            {
                return UsageLimitReading.Failed(UsageLimitState.Unavailable, "Claude Code could not be started.");
            }

            process.StandardInput.Close();
            _ = DrainAsync(process.StandardError);

            List<string> lines = [];
            while (await process.StandardOutput.ReadLineAsync(timeout.Token) is { } line)
            {
                lines.Add(line);
            }

            var result = ClaudeUsageParser.Parse(lines);
            if (result.ConsumedModelUsage)
            {
                _disabled = true;
                LogModelUsageDetected();
            }

            return result.Reading;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return UsageLimitReading.Failed(UsageLimitState.Unavailable, "Claude Code did not answer the usage request in time.");
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException
                                              or System.ComponentModel.Win32Exception)
        {
            return UsageLimitReading.Failed(UsageLimitState.Unavailable, "Claude Code could not be started.");
        }
        finally
        {
            if (process is not null)
            {
                Shutdown(process);
                process.Dispose();
            }
        }
    }

    private static string WorkingDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), "laneforge-usage");
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static async Task DrainAsync(StreamReader reader)
    {
        try
        {
            while (await reader.ReadLineAsync() is not null)
            {
            }
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException or InvalidOperationException)
        {
        }
    }

    private static void Shutdown(Process process)
    {
        try
        {
            if (!process.HasExited && !process.WaitForExit(1000))
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException
                                              or System.ComponentModel.Win32Exception)
        {
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Claude Code reported model usage for a usage read; Claude usage reads are disabled")]
    private partial void LogModelUsageDetected();
}
