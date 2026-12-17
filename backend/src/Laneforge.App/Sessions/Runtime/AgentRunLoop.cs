using System.Threading.Channels;
using Laneforge.Agents.Models.Events;
using Laneforge.App.Metrics;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Sessions.Events;
using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Sessions.Runtime;

[SingletonService]
internal sealed partial class AgentRunLoop(IServiceScopeFactory scopes, LiveSessions liveSessions, IRuntimeLocks locks, ILogger<AgentRunLoop> logger)
{
    private const int BatchSize = 64;

    public void Start(LiveSession live) => live.Loop = Task.Run(() => RunAsync(live));

    private async Task RunAsync(LiveSession live)
    {
        live.EnterLoop();
        var channel = Channel.CreateBounded<AgentEvent>(new BoundedChannelOptions(1024) { SingleReader = true, SingleWriter = true });
        var pump = PumpAsync(live, channel.Writer);
        var batch = new List<AgentEvent>(BatchSize);
        try
        {
            while (await channel.Reader.WaitToReadAsync())
            {
                batch.Clear();
                while (batch.Count < BatchSize && channel.Reader.TryRead(out var agentEvent))
                {
                    batch.Add(agentEvent);
                }

                AppMetrics.RunLoopBatchSize.Record(batch.Count);
                await ApplyBatchAsync(live, batch);
            }
        }
        finally
        {
            await pump;
            await EndAsync(live);
        }
    }

    private async Task PumpAsync(LiveSession live, ChannelWriter<AgentEvent> writer)
    {
        try
        {
            await foreach (var agentEvent in live.Session.Events(CancellationToken.None))
            {
                await writer.WriteAsync(agentEvent);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogPumpFailed(live.SessionId, exception);
        }
        finally
        {
            writer.TryComplete();
        }
    }

    private async Task ApplyBatchAsync(LiveSession live, List<AgentEvent> batch)
    {
        await using var scope = scopes.CreateAsyncScope();
        var applier = scope.ServiceProvider.GetRequiredService<AgentEventApplier>();
        var effects = scope.ServiceProvider.GetRequiredService<AgentEffectRunner>();
        try
        {
            AppliedEffects applied;
            using (await locks.AcquireAsync(new SessionWriteLock(live.SessionId), CancellationToken.None))
            {
                applied = await applier.ApplyLiveAsync(live, batch, CancellationToken.None);
            }

            await effects.RunAsync(live, applied, CancellationToken.None);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogBatchFailed(batch.Count, live.SessionId, exception);
        }
    }

    private async Task EndAsync(LiveSession live)
    {
        liveSessions.Remove(live);
        live.LaneLease.Dispose();
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var effects = await scope.ServiceProvider.GetRequiredService<SessionStarter>().EndRunAsync(live, CancellationToken.None);
            if (effects is not null)
            {
                await scope.ServiceProvider.GetRequiredService<AgentEffectRunner>().RunAsync(null, effects, CancellationToken.None);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogEndFailed(live.SessionId, exception);
        }
        finally
        {
            await live.Session.DisposeAsync();
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Applying {Count} events of session {SessionId} failed")]
    private partial void LogBatchFailed(int count, Guid sessionId, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Reading events of session {SessionId} failed")]
    private partial void LogPumpFailed(Guid sessionId, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Ending the run of session {SessionId} failed")]
    private partial void LogEndFailed(Guid sessionId, Exception exception);
}
