namespace Laneforge.Cli.Features.Hooks;

[RegisterCommands]
internal sealed class HookCommand(HostClient host)
{
    private const int WokenExitCode = 2;
    private const string SessionFileVariable = "LANEFORGE_CLAUDE_SESSION_FILE";
    private const string WaitSecondsVariable = "LANEFORGE_HOOK_WAIT_SECONDS";
    private const int DefaultWaitSeconds = 3300;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    /// <summary>Report a Claude Code hook event to the running Laneforge app</summary>
    /// <param name="hookEvent">session-start, stop, wait, pending-input, pre-tool-use or session-end</param>
    /// <param name="mode">quick for a short pending-input update</param>
    /// <param name="cancellationToken">Cancels the request</param>
    [Command("hook claude")]
    public async Task<int> ClaudeAsync(
        [Argument] string hookEvent,
        [Argument, HideDefaultValue] string mode = "",
        CancellationToken cancellationToken = default)
    {
        if (!HookEvents.TryGetClaude(hookEvent, mode, out var target))
        {
            return 0;
        }

        var input = await ReadInputAsync(cancellationToken);
        if (hookEvent == HookEvents.SessionStart)
        {
            await WriteSessionFileAsync(input, cancellationToken);
        }

        return hookEvent == HookEvents.Wait
            ? await WaitAsync(target.Route, target.Timeout, input, cancellationToken)
            : await PostAsync(target.Route, target.Timeout, input, cancellationToken);
    }

    /// <summary>Report a Codex hook event to the running Laneforge app</summary>
    /// <param name="hookEvent">session-start, stop or session-end</param>
    /// <param name="cancellationToken">Cancels the request</param>
    [Command("hook codex")]
    public async Task<int> CodexAsync([Argument] string hookEvent, CancellationToken cancellationToken = default)
    {
        if (!HookEvents.TryGetCodex(hookEvent, out var target))
        {
            return 0;
        }

        return await PostAsync(target.Route, target.Timeout, await ReadInputAsync(cancellationToken), cancellationToken);
    }

    private async Task<int> PostAsync(string route, TimeSpan timeout, byte[] input, CancellationToken cancellationToken)
    {
        var response = await host.PostHookAsync(route, input, timeout, cancellationToken);
        if (response.Status == HookResponseStatus.Delivered)
        {
            await using var output = Console.OpenStandardOutput();
            await output.WriteAsync(response.Body, cancellationToken);
        }

        return 0;
    }

    private async Task<int> WaitAsync(string route, TimeSpan timeout, byte[] input, CancellationToken cancellationToken)
    {
        var limit = TimeSpan.FromSeconds(
            int.TryParse(Environment.GetEnvironmentVariable(WaitSecondsVariable), out var seconds) ? seconds : DefaultWaitSeconds);
        var started = TimeProvider.System.GetTimestamp();
        while (TimeProvider.System.GetElapsedTime(started) < limit)
        {
            var response = await host.PostHookAsync(route, input, timeout, cancellationToken);
            switch (response.Status)
            {
                case HookResponseStatus.Delivered when response.Body.Length > 0:
                    await using (var error = Console.OpenStandardError())
                    {
                        await error.WriteAsync(response.Body, cancellationToken);
                        await error.WriteAsync("\n"u8.ToArray(), cancellationToken);
                    }

                    return WokenExitCode;
                case HookResponseStatus.Rejected:
                    return 0;
                case HookResponseStatus.Unreachable:
                    await Task.Delay(RetryDelay, cancellationToken);
                    break;
            }
        }

        return 0;
    }

    private static async Task<byte[]> ReadInputAsync(CancellationToken cancellationToken)
    {
        await using var input = Console.OpenStandardInput();
        using var buffer = new MemoryStream();
        await input.CopyToAsync(buffer, cancellationToken);
        return buffer.ToArray();
    }

    private static async Task WriteSessionFileAsync(byte[] input, CancellationToken cancellationToken)
    {
        if (Environment.GetEnvironmentVariable(SessionFileVariable) is not { Length: > 0 } path)
        {
            return;
        }

        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        try
        {
            await using var file = new FileStream(path, options);
            await file.WriteAsync(input, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }
}
