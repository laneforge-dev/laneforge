using System.Collections.Concurrent;
using Laneforge.Host.Features.LiveSessions.Models;

namespace Laneforge.Host.Features.LiveSessions.Services;

[SingletonService]
internal sealed class LiveSessionRegistry(TimeProvider timeProvider)
{
    private readonly ConcurrentDictionary<(AgentVendor Vendor, string ExternalSessionId), LiveSessionState> _sessions = new();

    public bool IsConnected(AgentVendor vendor, string? externalSessionId) =>
        externalSessionId is not null && _sessions.TryGetValue((vendor, externalSessionId), out var state) && state.Connected;

    public IReadOnlyList<QueuedLiveMessage> Queued(AgentVendor vendor, string? externalSessionId)
    {
        if (externalSessionId is null || !_sessions.TryGetValue((vendor, externalSessionId), out var state))
        {
            return [];
        }

        lock (state.Gate)
        {
            return [.. state.Messages];
        }
    }

    public void Connect(AgentVendor vendor, string externalSessionId)
    {
        var state = Get(vendor, externalSessionId);
        lock (state.Gate)
        {
            state.Connected = true;
        }
    }

    public void Disconnect(AgentVendor vendor, string externalSessionId)
    {
        if (!_sessions.TryRemove((vendor, externalSessionId), out var state))
        {
            return;
        }

        lock (state.Gate)
        {
            state.Connected = false;
            state.Messages.Clear();
            var waiter = state.Waiter;
            state.Waiter = null;
            waiter?.TrySetResult();
        }
    }

    public bool TryEnqueue(AgentVendor vendor, string externalSessionId, QueuedLiveMessage message)
    {
        if (!_sessions.TryGetValue((vendor, externalSessionId), out var state))
        {
            return false;
        }

        lock (state.Gate)
        {
            if (!state.Connected)
            {
                return false;
            }

            state.Messages.Add(message);
            state.Waiter?.TrySetResult();
            return true;
        }
    }

    public QueuedLiveMessage? Cancel(AgentVendor vendor, string externalSessionId, Guid messageId)
    {
        if (!_sessions.TryGetValue((vendor, externalSessionId), out var state))
        {
            return null;
        }

        lock (state.Gate)
        {
            var index = state.Messages.FindIndex(message => message.Id == messageId);
            if (index < 0)
            {
                return null;
            }

            var cancelled = state.Messages[index];
            state.Messages.RemoveAt(index);
            return cancelled;
        }
    }

    public IReadOnlyList<QueuedLiveMessage> TakeAll(AgentVendor vendor, string externalSessionId)
    {
        var state = Get(vendor, externalSessionId);
        lock (state.Gate)
        {
            state.Connected = true;
            return Take(state);
        }
    }

    public async Task<LiveWaitResult> WaitAsync(
        AgentVendor vendor,
        string externalSessionId,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var state = Get(vendor, externalSessionId);
        TaskCompletionSource waiter;
        lock (state.Gate)
        {
            state.Connected = true;
            if (state.Messages.Count > 0)
            {
                return new LiveWaitResult(Take(state), false);
            }

            state.Waiter?.TrySetResult();
            waiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            state.Waiter = waiter;
        }

        try
        {
            await waiter.Task.WaitAsync(timeout, timeProvider, cancellationToken);
        }
        catch (TimeoutException)
        {
        }

        lock (state.Gate)
        {
            if (!ReferenceEquals(state.Waiter, waiter))
            {
                return new LiveWaitResult([], true);
            }

            state.Waiter = null;
            return new LiveWaitResult(Take(state), false);
        }
    }

    private static List<QueuedLiveMessage> Take(LiveSessionState state)
    {
        List<QueuedLiveMessage> messages = [.. state.Messages];
        state.Messages.Clear();
        return messages;
    }

    private LiveSessionState Get(AgentVendor vendor, string externalSessionId) =>
        _sessions.GetOrAdd((vendor, externalSessionId), _ => new LiveSessionState());
}
