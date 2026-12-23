using System.Collections.Concurrent;
using Laneforge.Common.Abstraction.Testing;

namespace Laneforge.App.Sessions.Runtime;

[SingletonService]
internal sealed class LiveSessions : IResettableState
{
    private readonly ConcurrentDictionary<Guid, LiveSession> _bySession = new();

    public bool IsLive(Guid sessionId) => _bySession.ContainsKey(sessionId);

    public async ValueTask ResetAsync(CancellationToken cancellationToken)
    {
        await StopAllAsync(cancellationToken);
        _bySession.Clear();
    }

    public LiveSession? Find(Guid sessionId) => _bySession.TryGetValue(sessionId, out var live) ? live : null;

    public bool IsLaneBusy(Guid laneId)
    {
        foreach (var live in _bySession.Values)
        {
            if (live.LaneId == laneId && live.IsBusy)
            {
                return true;
            }
        }

        return false;
    }

    public bool HasPendingStart(Guid laneId)
    {
        foreach (var live in _bySession.Values)
        {
            if (live.LaneId == laneId && live.Session.ExternalSessionId is null)
            {
                return true;
            }
        }

        return false;
    }

    public LiveSession Register(LiveSessionStart start)
    {
        var live = new LiveSession(start);
        if (!_bySession.TryAdd(start.SessionId, live))
        {
            throw new InvalidOperationException("The session is already live.");
        }

        return live;
    }

    public void Remove(LiveSession live) => _bySession.TryRemove(new KeyValuePair<Guid, LiveSession>(live.SessionId, live));

    public IReadOnlyList<LiveSession> All() => [.. _bySession.Values];

    public IReadOnlyList<LiveSession> ForLane(Guid laneId)
    {
        var result = new List<LiveSession>();
        foreach (var live in _bySession.Values)
        {
            if (live.LaneId == laneId)
            {
                result.Add(live);
            }
        }

        return result;
    }

    public IReadOnlyList<LiveSession> ForRepository(Guid repositoryId)
    {
        var result = new List<LiveSession>();
        foreach (var live in _bySession.Values)
        {
            if (live.RepositoryId == repositoryId)
            {
                result.Add(live);
            }
        }

        return result;
    }

    public async Task StopLaneAsync(Guid laneId, CancellationToken cancellationToken)
    {
        foreach (var live in ForLane(laneId))
        {
            await live.InterruptThenStopAsync(LiveStopReason.Deletion, cancellationToken);
        }
    }

    public async Task StopRepositoryAsync(Guid repositoryId, CancellationToken cancellationToken)
    {
        foreach (var live in ForRepository(repositoryId))
        {
            await live.InterruptThenStopAsync(LiveStopReason.Deletion, cancellationToken);
        }
    }

    public Task StopAllAsync(CancellationToken cancellationToken)
    {
        var stops = new List<Task>(_bySession.Count);
        foreach (var live in _bySession.Values)
        {
            stops.Add(live.StopAsync(LiveStopReason.Shutdown, cancellationToken));
        }

        return Task.WhenAll(stops);
    }
}
