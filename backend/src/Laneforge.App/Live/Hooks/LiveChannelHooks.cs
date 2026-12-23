using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Live.Channels;
using Laneforge.App.Live.Messages;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.PendingInputs;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Common.Runtime;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Live.Hooks;

[ScopedService]
internal sealed class LiveChannelHooks(
    IUnitOfWorkFactory unitOfWork,
    LiveChannels channels,
    LiveMessageQueue queue,
    PendingInputCoordinator pendingInputs,
    IClientEventPublisher events,
    SessionViews views,
    IOptions<LiveOptions> options)
{
    public async Task<AgentHookResult> ConnectAsync(IAgent agent, AgentSessionRecord session, CancellationToken cancellationToken)
    {
        if (KeyOf(agent, session) is not { } key)
        {
            return DefaultHookResult.Instance;
        }

        if (channels.Connect(key))
        {
            events.Publish(new AgentSessionChanged(session.Id, await views.ToContractAsync(session, cancellationToken)));
        }

        return DefaultHookResult.Instance;
    }

    public async Task<AgentHookResult> DisconnectAsync(IAgent agent, AgentSessionRecord session, CancellationToken cancellationToken)
    {
        if (KeyOf(agent, session) is not { } key)
        {
            return DefaultHookResult.Instance;
        }

        channels.Disconnect(key);
        await using (var work = unitOfWork.Begin())
        {
            await queue.DropAllAsync(work, session, cancellationToken);
            pendingInputs.ResolveAll(work, session.Id, PendingInputSourceContract.Hook, PendingInputStatusContract.SessionEnded);
            work.Events.Publish(new AgentSessionChanged(session.Id, await views.ToContractAsync(session, cancellationToken)));
            await work.CommitAsync(cancellationToken);
        }

        return DefaultHookResult.Instance;
    }

    public async Task<AgentHookResult> TurnStoppedAsync(IAgent agent, AgentSessionRecord session, TurnStoppedHookRequest stopped, CancellationToken cancellationToken)
    {
        if (KeyOf(agent, session) is null)
        {
            return DefaultHookResult.Instance;
        }

        await using var work = unitOfWork.Begin();
        pendingInputs.ResolveAll(work, session.Id, PendingInputSourceContract.Hook, PendingInputStatusContract.AnsweredElsewhere);
        IReadOnlyList<QueuedMessage> messages = stopped.AlreadyContinued ? [] : await queue.TakeAllAsync(work, session, cancellationToken);
        await work.CommitAsync(cancellationToken);
        return messages.Count == 0 ? DefaultHookResult.Instance : new ContinueHookResult(QueuedPrompt.Compose(messages));
    }

    public async Task<AgentHookResult> WaitAsync(IAgent agent, AgentSessionRecord session, CancellationToken cancellationToken)
    {
        if (KeyOf(agent, session) is not { } key)
        {
            return DefaultHookResult.Instance;
        }

        if (channels.Connect(key))
        {
            events.Publish(new AgentSessionChanged(session.Id, await views.ToContractAsync(session, cancellationToken)));
        }

        using var registration = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var waiting = channels.WaitAsync(key, options.Value.WaitTimeout, registration.Token);
        PendingWait<bool> wait;
        try
        {
            if (await TakeAsync(session, cancellationToken) is { } queued)
            {
                return queued;
            }

            wait = await waiting;
        }
        catch (OperationCanceledException)
        {
            return DefaultHookResult.Instance;
        }
        finally
        {
            await registration.CancelAsync();
        }

        return wait.Outcome switch
        {
            PendingWaitOutcome.Resolved => await TakeAsync(session, cancellationToken) ?? DefaultHookResult.Instance,
            PendingWaitOutcome.TimedOut => RetryHookResult.Instance,
            _ => DefaultHookResult.Instance
        };
    }

    private async Task<AgentHookResult?> TakeAsync(AgentSessionRecord session, CancellationToken cancellationToken)
    {
        await using var work = unitOfWork.Begin();
        var messages = await queue.TakeAllAsync(work, session, cancellationToken);
        if (messages.Count == 0)
        {
            return null;
        }

        await work.CommitAsync(cancellationToken);
        return new ContinueHookResult(QueuedPrompt.Compose(messages));
    }

    private static LiveChannelKey? KeyOf(IAgent agent, AgentSessionRecord session) =>
        agent.Descriptor.LiveMode == AgentLiveMode.Exclusive && session.ExternalSessionId is { } externalId
            ? new LiveChannelKey(session.AgentId, externalId)
            : null;
}
