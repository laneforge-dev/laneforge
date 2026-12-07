using System.Diagnostics;
using Laneforge.Core.Agents.Codex.Protocol.JsonRpc;
using Laneforge.Core.Agents.Common;
using Laneforge.Core.Agents.Json;

namespace Laneforge.Core.Agents.Codex;

[SingletonService]
internal sealed class CodexAccountChecker(IOptions<CodexOptions> options, IAgentProcessLauncher launcher, TimeProvider timeProvider)
{
    private const long InitializeId = 1;
    private const long AccountReadId = 2;

    public async Task<CodexLoginStatus> CheckAsync(string executablePath, CancellationToken cancellationToken)
    {
        using var requestTimeout = new CancellationTokenSource(options.Value.RequestTimeout, timeProvider);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, requestTimeout.Token);

        Process? process = null;
        try
        {
            process = launcher.Start(launcher.CreateStartInfo(executablePath, null, ["app-server"]));
            if (process is null)
            {
                return CodexLoginStatus.Unknown;
            }

            _ = DrainAsync(process.StandardError);
            await WriteLineAsync(process, CodexMessages.Initialize(InitializeId), timeout.Token);
            if (await ReadResponseAsync(process, InitializeId, timeout.Token) is null)
            {
                return CodexLoginStatus.Unknown;
            }

            await WriteLineAsync(process, CodexMessages.Initialized(), timeout.Token);
            await WriteLineAsync(process, CodexMessages.AccountRead(AccountReadId), timeout.Token);
            return await ReadResponseAsync(process, AccountReadId, timeout.Token) is { } response
                ? CodexAccountParser.Parse(response)
                : CodexLoginStatus.Unknown;
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or OperationCanceledException
                                              or System.ComponentModel.Win32Exception)
        {
            return CodexLoginStatus.Unknown;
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
