using System.Diagnostics;
using Laneforge.Core.Agents.Codex.Protocol.JsonRpc;
using Laneforge.Core.Agents.Json;

namespace Laneforge.Core.Agents.Codex;

[SingletonService]
internal sealed class CodexAppServerProbe(IOptions<CodexOptions> options, IAgentProcessLauncher launcher, TimeProvider timeProvider)
{
    private const long InitializeId = 1;
    private const long RequestId = 2;

    public Task<JsonRpcMessage?> RequestAsync(
        string executablePath,
        Func<long, string> createRequest,
        CancellationToken cancellationToken) =>
        RequestAsync(executablePath, createRequest, new Dictionary<string, string>(StringComparer.Ordinal), cancellationToken);

    public async Task<JsonRpcMessage?> RequestAsync(
        string executablePath,
        Func<long, string> createRequest,
        IReadOnlyDictionary<string, string> environment,
        CancellationToken cancellationToken)
    {
        using var requestTimeout = new CancellationTokenSource(options.Value.RequestTimeout, timeProvider);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, requestTimeout.Token);

        Process? process = null;
        try
        {
            var startInfo = launcher.CreateStartInfo(executablePath, null, ["app-server"]);
            foreach (var (name, value) in environment)
            {
                startInfo.Environment[name] = value;
            }

            process = launcher.Start(startInfo);
            if (process is null)
            {
                return null;
            }

            _ = DrainAsync(process.StandardError);
            await WriteLineAsync(process, CodexMessages.Initialize(InitializeId), timeout.Token);
            if (await ReadResponseAsync(process, InitializeId, timeout.Token) is null)
            {
                return null;
            }

            await WriteLineAsync(process, CodexMessages.Initialized(), timeout.Token);
            await WriteLineAsync(process, createRequest(RequestId), timeout.Token);
            return await ReadResponseAsync(process, RequestId, timeout.Token);
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or OperationCanceledException
                                              or System.ComponentModel.Win32Exception)
        {
            return null;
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

    private static async Task WriteLineAsync(Process process, string line, CancellationToken cancellationToken)
    {
        await process.StandardInput.WriteLineAsync(line.AsMemory(), cancellationToken);
        await process.StandardInput.FlushAsync(cancellationToken);
    }

    private static async Task<JsonRpcMessage?> ReadResponseAsync(Process process, long id, CancellationToken cancellationToken)
    {
        while (await process.StandardOutput.ReadLineAsync(cancellationToken) is { } line)
        {
            if (JsonLine.TryRead(line, CodexJsonContext.Default.JsonRpcMessage) is { Method: null, NumericId: { } responseId } message
                && responseId == id)
            {
                return message;
            }
        }

        return null;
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
            if (!process.HasExited)
            {
                process.StandardInput.Close();
                if (!process.WaitForExit(1000))
                {
                    process.Kill(entireProcessTree: true);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException
                                              or System.ComponentModel.Win32Exception)
        {
        }
    }
}
