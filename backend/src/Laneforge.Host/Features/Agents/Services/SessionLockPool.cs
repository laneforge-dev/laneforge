namespace Laneforge.Host.Features.Agents.Services;

internal abstract class SessionLockPool
{
    private readonly object _sync = new();
    private readonly Dictionary<Guid, Entry> _entries = [];

    public async Task<T> RunAsync<T>(Guid sessionId, Func<Task<T>> action, CancellationToken cancellationToken = default)
    {
        var entry = Rent(sessionId);
        var acquired = false;
        try
        {
            await entry.Gate.WaitAsync(cancellationToken);
            acquired = true;
            return await action();
        }
        finally
        {
            if (acquired)
            {
                entry.Gate.Release();
            }

            Return(sessionId, entry);
        }
    }

    public Task RunAsync(Guid sessionId, Func<Task> action, CancellationToken cancellationToken = default) =>
        RunAsync<object?>(sessionId, async () =>
        {
            await action();
            return null;
        }, cancellationToken);

    private Entry Rent(Guid sessionId)
    {
        lock (_sync)
        {
            if (!_entries.TryGetValue(sessionId, out var entry))
            {
                entry = new Entry();
                _entries.Add(sessionId, entry);
            }

            entry.Users++;
            return entry;
        }
    }

    private void Return(Guid sessionId, Entry entry)
    {
        lock (_sync)
        {
            entry.Users--;
            if (entry.Users == 0 && _entries.Remove(sessionId, out var removed))
            {
                removed.Gate.Dispose();
            }
        }
    }

    private sealed class Entry
    {
        public SemaphoreSlim Gate { get; } = new(1, 1);

        public int Users { get; set; }
    }
}
