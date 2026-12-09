using System.Diagnostics;
using Laneforge.Core.Agents.ClaudeCode;

namespace Laneforge.Core.Agents.Common;

[SingletonService]
internal sealed class AgentCliRunner(IAgentProcessLauncher launcher)
{
    public async Task<string?> RunAsync(
        string executablePath,
        IReadOnlyList<string> arguments,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        var startInfo = launcher.CreateStartInfo(executablePath, null, arguments);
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
            var stdout = process.StandardOutput.ReadToEndAsync(deadline.Token);
            var stderr = process.StandardError.ReadToEndAsync(deadline.Token);
            await process.WaitForExitAsync(deadline.Token);
            await stderr;
            var output = await stdout;
            return process.ExitCode == 0 ? output : null;
        }
        catch (OperationCanceledException)
        {
            Kill(process);
            cancellationToken.ThrowIfCancellationRequested();
            return null;
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            return null;
        }
        finally
        {
            process?.Dispose();
        }
    }

    private static void Kill(Process? process)
    {
        try
        {
            if (process is { HasExited: false })
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
        }
    }
}
