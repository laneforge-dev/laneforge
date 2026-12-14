using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Live;
using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.Cli.Commands.Hooks;

[RegisterCommands]
internal sealed class HookCommand(IAgentFactory agents, ILiveApp live, IBufferPool pool, TimeProvider time)
{
    private const int WokenExitCode = 2;
    private const string WaitSecondsVariable = "LANEFORGE_HOOK_WAIT_SECONDS";
    private const int DefaultWaitSeconds = 3300;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    [Command("hook")]
    public async Task<int> RunAsync([Argument] string agentId, [Argument] string hookKind, CancellationToken cancellationToken = default)
    {
        if (!AgentHookKindText.TryParse(hookKind, out var kind) || Find(agentId) is not { } agent)
        {
            return 0;
        }

        var spec = agent.Hooks.Describe(kind);
        if (!spec.Supported)
        {
            return 0;
        }

        using var payload = await ReadInputAsync(cancellationToken);
        if (spec.WritesSessionFile)
        {
            await SessionFileWriter.WriteAsync(payload.Written, cancellationToken);
        }

        if (live is Live.RemoteLiveApp remote)
        {
            remote.HookTimeout = spec.Timeout;
        }

        return spec.IsWait
            ? await WaitAsync(agent.Descriptor.Id, kind, payload.Written, cancellationToken)
            : await PostAsync(agent.Descriptor.Id, kind, payload.Written, cancellationToken);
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
        try
        {
            var reply = await live.HookAsync(agentId, kind, payload, cancellationToken);
            using var body = reply.Body;
            if (reply.Status == HookReplyStatus.Answered && body is not null)
            {
                await using var output = Console.OpenStandardOutput();
                await output.WriteAsync(body.Written, cancellationToken);
            }
        }
        catch (HostNotRunningException)
        {
        }

        return 0;
    }

    private async Task<int> WaitAsync(AgentId agentId, AgentHookKind kind, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken)
    {
        var limit = TimeSpan.FromSeconds(
            int.TryParse(Environment.GetEnvironmentVariable(WaitSecondsVariable), out var seconds) ? seconds : DefaultWaitSeconds);
        var started = time.GetTimestamp();
        while (time.GetElapsedTime(started) < limit)
        {
            HookReply reply;
            try
            {
                reply = await live.HookAsync(agentId, kind, payload, cancellationToken);
            }
            catch (HostNotRunningException)
            {
                await Task.Delay(RetryDelay, time, cancellationToken);
                continue;
            }

            using var body = reply.Body;
            switch (reply.Status)
            {
                case HookReplyStatus.Answered when body is not null:
                    await using (var error = Console.OpenStandardError())
                    {
                        await error.WriteAsync(body.Written, cancellationToken);
                        await error.WriteAsync("\n"u8.ToArray(), cancellationToken);
                    }

                    return WokenExitCode;
                case HookReplyStatus.Default:
                    return 0;
            }
        }

        return 0;
    }

    private async Task<IPooledBuffer<byte>> ReadInputAsync(CancellationToken cancellationToken)
    {
        var buffer = pool.Rent<byte>(4096);
        try
        {
            await using var input = Console.OpenStandardInput();
            while (true)
            {
                var memory = buffer.GetMemory(4096);
                var read = await input.ReadAsync(memory, cancellationToken);
                if (read == 0)
                {
                    return buffer;
                }

                buffer.Advance(read);
            }
        }
        catch
        {
            buffer.Dispose();
            throw;
        }
    }
}
