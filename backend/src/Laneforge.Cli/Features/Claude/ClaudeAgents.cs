using System.ComponentModel;
using System.Diagnostics;
using Laneforge.Core.Abstraction.Agents;

namespace Laneforge.Cli.Features.Claude;

[SingletonService]
internal sealed class ClaudeAgents(IAgentProcessLauncher launcher)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(4);

    public async Task<IReadOnlyList<ClaudeAgent>?> ListAsync(string executable, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);
        Process? process = null;
        try
        {
            process = launcher.Start(launcher.CreateStartInfo(executable, null, ["agents", "--json"]));
            if (process is null)
            {
                return null;
            }

            process.StandardInput.Close();
            var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var error = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);
            await error;
            return process.ExitCode == 0 ? Parse(await output) : null;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            TryKill(process);
            return null;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException or JsonException)
        {
            return null;
        }
        finally
        {
            process?.Dispose();
        }
    }

    private static IReadOnlyList<ClaudeAgent>? Parse(string output)
    {
        using var document = JsonDocument.Parse(output);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        return
        [
            .. document.RootElement.EnumerateArray()
                .Where(agent => agent.ValueKind == JsonValueKind.Object)
                .Select(agent => new ClaudeAgent(
                    Text(agent, "sessionId"),
                    agent.TryGetProperty("pid", out var pid) && pid.TryGetInt32(out var value) ? value : 0,
                    Text(agent, "status")))
        ];
    }

    private static string Text(JsonElement agent, string name) =>
        agent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";

    private static void TryKill(Process? process)
    {
        try
        {
            if (process is { HasExited: false })
            {
                process.Kill();
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception)
        {
        }
    }
}
