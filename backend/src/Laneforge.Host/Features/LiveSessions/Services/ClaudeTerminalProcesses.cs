using System.Diagnostics;
using System.Text.Json;
using Laneforge.Core.Agents.ClaudeCode;
using Laneforge.Core.Agents.Common;

namespace Laneforge.Host.Features.LiveSessions.Services;

[SingletonService(typeof(IClaudeTerminalProcesses))]
internal sealed class ClaudeTerminalProcesses(
    IAgentExecutableLocator executables,
    IAgentProcessLauncher launcher,
    IOptions<ClaudeCodeOptions> options) : IClaudeTerminalProcesses
{
    public async Task<bool?> IsActiveAsync(string externalSessionId, CancellationToken cancellationToken)
    {
        if (executables.TryResolve("claude", options.Value.ExecutablePath) is not { } executable)
        {
            return null;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(4));
        var startInfo = launcher.CreateStartInfo(executable, null, ["agents", "--json"]);
        foreach (var name in startInfo.Environment.Keys.Where(ClaudeCodeAdapter.IsInheritedClaudeVariable).ToArray())
        {
            startInfo.Environment.Remove(name);
        }

        Process? process = null;
        try
        {
            process = launcher.Start(startInfo);
            if (process is null)
            {
                return null;
            }

            process.StandardInput.Close();
            var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var stderr = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);
            await stderr;
            var output = await stdout;
            if (process.ExitCode != 0)
            {
                return null;
            }

            using var list = JsonDocument.Parse(output);
            if (list.RootElement.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            return list.RootElement.EnumerateArray().Any(agent =>
                agent.ValueKind == JsonValueKind.Object
                && agent.TryGetProperty("sessionId", out var id)
                && id.ValueKind == JsonValueKind.String
                && string.Equals(id.GetString(), externalSessionId, StringComparison.OrdinalIgnoreCase));
        }
        catch (OperationCanceledException)
        {
            try
            {
                if (process is { HasExited: false })
                {
                    process.Kill();
                }
            }
            catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
            }

            cancellationToken.ThrowIfCancellationRequested();
            return null;
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException or IOException or JsonException)
        {
            return null;
        }
        finally
        {
            process?.Dispose();
        }
    }

    public static bool HasExited(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return process.HasExited;
        }
        catch (ArgumentException)
        {
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
