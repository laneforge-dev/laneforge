using System.Text;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Launcher;
using Laneforge.App.Abstraction.Live;
using Laneforge.Testing.Fakes;

namespace Laneforge.Cli.IntegrationTests.Support;

internal sealed class RecordingLiveApp : ILiveApp
{
    private readonly Queue<Func<HookReply>> _replies = new();

    public List<HookCall> Hooks { get; } = [];

    public List<AgentLaunchReport> Reports { get; } = [];

    public AgentLaunchDecision Decision { get; init; } = AgentLaunchDecision.Run;

    public RecordingLiveApp Answers(string body) => Enqueue(() =>
    {
        var buffer = new CountingBufferPool().Rent<byte>();
        buffer.Append(Encoding.UTF8.GetBytes(body));
        return new HookReply(HookReplyStatus.Answered, buffer);
    });

    public RecordingLiveApp Retries() => Enqueue(() => new HookReply(HookReplyStatus.Retry, null));

    public RecordingLiveApp Throws(Exception exception) => Enqueue(() => throw exception);

    public Task<HookReply> HookAsync(AgentId agentId, AgentHookKind hookKind, ReadOnlyMemory<byte> body, CancellationToken cancellationToken)
    {
        Hooks.Add(new HookCall(agentId.Value, hookKind, Encoding.UTF8.GetString(body.Span)));
        return Task.FromResult(_replies.TryDequeue(out var reply) ? reply() : new HookReply(HookReplyStatus.Default, null));
    }

    public Task<AgentLaunchDecision> ReportLauncherAsync(AgentLaunchReport report, CancellationToken cancellationToken)
    {
        Reports.Add(report);
        return Task.FromResult(Decision);
    }

    public Task<TResult> SendAsync<TResult>(ILiveCommand<TResult> command, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    private RecordingLiveApp Enqueue(Func<HookReply> reply)
    {
        _replies.Enqueue(reply);
        return this;
    }
}
