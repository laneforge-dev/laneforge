using System.Globalization;
using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Live;
using Laneforge.Cli.Live;
using Laneforge.Common.Abstraction.Environment;
using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.Cli.Commands.Hooks;

[RegisterCommands]
[SingletonService]
internal sealed class HookCommand(
    IAgentFactory agents,
    ILiveApp live,
    IBufferPool pool,
    SessionFileWriter sessionFile,
    IUserEnvironment environment,
    TerminalStreams streams,
    TimeProvider time)
{
    public const string Name = "hook";
    public const int WokenExitCode = 2;
    public const string WaitSecondsVariable = "LANEFORGE_HOOK_WAIT_SECONDS";

    private const int DefaultWaitSeconds = 3300;
    private const int ReadSize = 4096;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);
    private static readonly byte[] NewLine = "\n"u8.ToArray();

    /// <summary>Report an agent hook event from standard input to the running Laneforge app</summary>
    /// <param name="agentId">Agent id, for example claude-code or codex</param>
    /// <param name="hookKind">session-start, session-end, stop, wait, permission-request, activity or share-file</param>
    /// <param name="cancellationToken">Cancels the request</param>
    [Command(Name)]
    public async Task<int> RunAsync([Argument] string agentId, [Argument] string hookKind, CancellationToken cancellationToken = default)
    {
        if (!AgentHookKindText.TryParse(hookKind, out var kind) || Find(agentId) is not { } agent)
        {
            return CommandExitCodes.Success;
        }

        var spec = agent.Hooks.Describe(kind);
        if (!spec.Supported)
        {
            return CommandExitCodes.Success;
        }

        using var payload = await ReadInputAsync(cancellationToken);
        if (spec.WritesSessionFile)
        {
            await sessionFile.WriteAsync(payload.Written, cancellationToken);
        }

        try
        {
            return spec.IsWait
                ? await WaitAsync(agent.Descriptor.Id, kind, payload.Written, cancellationToken)
                : await PostAsync(agent.Descriptor.Id, kind, payload.Written, cancellationToken);
        }
        catch (CliException exception)
        {
            await streams.Error.WriteLineAsync(exception.Message);
            return exception.Kind == LaneforgeErrorKind.Unavailable ? CommandExitCodes.Unavailable : CommandExitCodes.Failed;
        }
    }

    private IAgent? Find(string agentId)
    {
        try
        {
            return agents.Get(new AgentId(agentId));
        }
        catch (AgentNotFoundException)
        {
            return null;
        }
    }

    private async Task<int> PostAsync(AgentId agentId, AgentHookKind kind, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken)
    {
        var reply = await live.HookAsync(agentId, kind, payload, cancellationToken);
        using var body = reply.Body;
        if (reply.Status == HookReplyStatus.Answered && body is not null)
        {
            await streams.RawOutput.WriteAsync(body.Written, cancellationToken);
            await streams.RawOutput.FlushAsync(cancellationToken);
        }

        return CommandExitCodes.Success;
    }

    private async Task<int> WaitAsync(AgentId agentId, AgentHookKind kind, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken)
    {
        var limit = WaitLimit();
        var started = time.GetTimestamp();
        while (time.GetElapsedTime(started) < limit)
        {
            HookReply reply;
            try
            {
                reply = await live.HookAsync(agentId, kind, payload, cancellationToken);
            }
            catch (CliException exception) when (exception.Kind == LaneforgeErrorKind.Unavailable)
            {
                await Task.Delay(RetryDelay, time, cancellationToken);
                continue;
            }

            using var body = reply.Body;
            switch (reply.Status)
            {
                case HookReplyStatus.Answered when body is not null:
                    await streams.RawError.WriteAsync(body.Written, cancellationToken);
                    await streams.RawError.WriteAsync(NewLine, cancellationToken);
                    await streams.RawError.FlushAsync(cancellationToken);
                    return WokenExitCode;
                case HookReplyStatus.Default:
                    return CommandExitCodes.Success;
            }
        }

        return CommandExitCodes.Success;
    }

    private TimeSpan WaitLimit() =>
        TimeSpan.FromSeconds(int.TryParse(environment.Variable(WaitSecondsVariable), CultureInfo.InvariantCulture, out var seconds) ? seconds : DefaultWaitSeconds);

    private async Task<IPooledBuffer<byte>> ReadInputAsync(CancellationToken cancellationToken)
    {
        var buffer = pool.Rent<byte>(ReadSize);
        try
        {
            while (await streams.Input.ReadAsync(buffer.GetMemory(ReadSize), cancellationToken) is var read and > 0)
            {
                buffer.Advance(read);
            }

            return buffer;
        }
        catch
        {
            buffer.Dispose();
            throw;
        }
    }
}
