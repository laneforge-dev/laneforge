using System.Collections.Concurrent;
using Laneforge.Agents.Models.PendingInputs;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Abstraction.Testing;
using Laneforge.Common.Runtime;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.PendingInputs;

[SingletonService]
internal sealed class PendingInputs(IRuntimeFactory runtime) : IResettableState
{
    private readonly ConcurrentDictionary<Guid, PendingInputEntry> _open = new();
    private readonly IPendingWaiters<Guid, PendingInputAnswer> _waiters = runtime.CreateWaiters<Guid, PendingInputAnswer>();

    public void Open(PendingInputEntry entry) => _open[entry.Id] = entry;

    public ValueTask ResetAsync(CancellationToken cancellationToken)
    {
        _waiters.CancelAll();
        _open.Clear();
        return ValueTask.CompletedTask;
    }

    public PendingInputEntry? Find(Guid id) => _open.TryGetValue(id, out var entry) ? entry : null;

    public PendingInputEntry? FindSame(Guid sessionId, string inputFingerprint)
    {
        foreach (var entry in _open.Values)
        {
            if (entry.SessionId == sessionId && string.Equals(entry.InputFingerprint, inputFingerprint, StringComparison.Ordinal))
            {
                return entry;
            }
        }

        return null;
    }

    public PendingInputEntry? Take(Guid id) => _open.TryRemove(id, out var entry) ? entry : null;

    public IReadOnlyList<PendingInputEntry> ListOpen(Guid? laneId)
    {
        var result = new List<PendingInputEntry>();
        foreach (var entry in _open.Values)
        {
            if (laneId is null || entry.LaneId == laneId)
            {
                result.Add(entry);
            }
        }

        result.Sort(static (left, right) => right.CreatedAt.CompareTo(left.CreatedAt));
        return result;
    }

    public IReadOnlyList<PendingInputEntry> OpenFor(Guid sessionId, PendingInputSourceContract? source)
    {
        var result = new List<PendingInputEntry>();
        foreach (var entry in _open.Values)
        {
            if (entry.SessionId == sessionId && (source is null || entry.Source == source))
            {
                result.Add(entry);
            }
        }

        return result;
    }

    public Task<PendingWait<PendingInputAnswer>> WaitAsync(Guid id, TimeSpan timeout, CancellationToken cancellationToken) =>
        _waiters.WaitAsync(id, timeout, cancellationToken);

    public void StopWaiting(Guid id) => _waiters.TryCancel(id);

    public void Signal(Guid id, PendingInputAnswer? answer)
    {
        if (answer is not null)
        {
            _waiters.TryResolve(id, answer);
        }
        else
        {
            _waiters.TryCancel(id);
        }
    }
}
