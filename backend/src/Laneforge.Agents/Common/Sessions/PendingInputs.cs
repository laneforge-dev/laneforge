namespace Laneforge.Agents.Common.Sessions;

internal sealed class PendingInputs<TPayload>
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, TPayload> _open = new(StringComparer.Ordinal);

    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _open.Count;
            }
        }
    }

    public void Open(string requestId, TPayload payload)
    {
        lock (_lock)
        {
            _open[requestId] = payload;
        }
    }

    public TPayload Take(string requestId)
    {
        lock (_lock)
        {
            return _open.Remove(requestId, out var payload) ? payload : throw new InputAlreadyClosedException(requestId);
        }
    }

    public bool TryCancel(string requestId)
    {
        lock (_lock)
        {
            return _open.Remove(requestId);
        }
    }

    public void Clear(List<AgentEvent> events, PendingInputStatus status)
    {
        lock (_lock)
        {
            foreach (var requestId in _open.Keys)
            {
                events.Add(new InputClosed(requestId, status));
            }

            _open.Clear();
        }
    }
}
