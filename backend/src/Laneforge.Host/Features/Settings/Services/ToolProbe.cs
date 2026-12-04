using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Laneforge.Host.Features.Settings.Models;
using Laneforge.Host.Features.Settings.Options;

namespace Laneforge.Host.Features.Settings.Services;

[SingletonService]
internal sealed partial class ToolProbe(IOptions<GitHubCliOptions> options)
{
    public async Task<string?> ReadVersionAsync(string? executablePath, CancellationToken cancellationToken)
    {
        if (executablePath is null)
        {
            return null;
        }

        var result = await RunAsync(executablePath, ["--version"], cancellationToken);
        return result is { Started: true, ExitCode: 0 } && VersionPattern().Match(result.Output) is { Success: true } match
            ? match.Value
            : null;
    }

    public async Task<bool?> IsGitHubAuthenticatedAsync(string? executablePath, CancellationToken cancellationToken)
    {
        if (executablePath is null)
        {
            return null;
        }

        var result = await RunAsync(executablePath, ["auth", "status"], cancellationToken);
        return result.Started ? result.ExitCode == 0 : null;
    }

    private async Task<ToolProbeResult> RunAsync(string executable, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(executable)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        Process? process;
        try
        {
            process = Process.Start(startInfo);
        }
        catch (Win32Exception)
        {
            return new ToolProbeResult(false, -1, string.Empty);
        }

        if (process is null)
        {
            return new ToolProbeResult(false, -1, string.Empty);
        }

        using (process)
        {
            process.StandardInput.Close();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(options.Value.ProbeTimeout);
            var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var error = process.StandardError.ReadToEndAsync(timeout.Token);
            try
            {
                await process.WaitForExitAsync(timeout.Token);
                return new ToolProbeResult(true, process.ExitCode, await output + await error);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                process.Kill(entireProcessTree: true);
                return new ToolProbeResult(false, -1, string.Empty);
            }
        }
    }

    [GeneratedRegex(@"\d+\.\d+(\.\d+)?([-+][0-9A-Za-z.-]+)?")]
    private static partial Regex VersionPattern();
}
