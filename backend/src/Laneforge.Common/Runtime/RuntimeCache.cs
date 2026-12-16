using System.Diagnostics.CodeAnalysis;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Metrics;

namespace Laneforge.Common.Runtime;

internal sealed class RuntimeCache<TKey, TValue> : IRuntimeCache<TKey, TValue> where TKey : notnull
{
    private readonly object _gate = new();
    private readonly Dictionary<TKey, RuntimeCacheEntry<TValue>> _entries;
    private readonly Dictionary<TKey, Task<TValue>> _pending;
    private readonly RuntimeCacheOptions _options;
    private readonly Func<TValue, long>? _sizeOf;
    private readonly TimeProvider _time;

    public RuntimeCache(RuntimeCacheOptions options, IEqualityComparer<TKey>? comparer, Func<TValue, long>? sizeOf, TimeProvider time)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Name);
        if (options.MaxEntries is <= 0 || options.MaxBytes is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options));
        }

        if (options.MaxBytes is not null && sizeOf is null)
        {
            throw new ArgumentException("MaxBytes requires a size selector.", nameof(sizeOf));
        }

        _options = options;
        _sizeOf = sizeOf;
        _time = time;
        _entries = new(comparer ?? EqualityComparer<TKey>.Default);
        _pending = new(comparer ?? EqualityComparer<TKey>.Default);
    }

    public int Count
    {
        get
        {
            lock (_gate)
            {
                RemoveExpired();
                return _entries.Count;
            }
        }
    }

    public ValueTask<TValue> GetOrCreateAsync(TKey key, Func<TKey, CancellationToken, Task<TValue>> create, CancellationToken cancellationToken) =>
        GetOrCreateAsync(key, create, static (cacheKey, factory, token) => factory(cacheKey, token), cancellationToken);

    public async ValueTask<TValue> GetOrCreateAsync<TState>(TKey key, TState state, Func<TKey, TState, CancellationToken, Task<TValue>> create, CancellationToken cancellationToken)
    {
        if (TryGet(key, out var value))
        {
            return value;
        }

        Task<TValue> task;
        TaskCompletionSource<TValue>? completion = null;
        lock (_gate)
        {
            if (!_pending.TryGetValue(key, out task!))
            {
                completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
                task = completion.Task;
                _pending.Add(key, task);
            }
        }

        if (completion is not null)
        {
            _ = CreateAndStoreAsync(key, state, create, completion);
        }

        return await task.WaitAsync(cancellationToken);
    }

    private async Task CreateAndStoreAsync<TState>(
        TKey key,
        TState state,
        Func<TKey, TState, CancellationToken, Task<TValue>> create,
        TaskCompletionSource<TValue> completion)
    {
        try
        {
            var value = await create(key, state, CancellationToken.None);
            lock (_gate)
            {
                if (IsPending(key, completion.Task))
                {
                    Store(key, value);
                }
            }

            completion.TrySetResult(value);
        }
        catch (Exception exception)
        {
            completion.TrySetException(exception);
        }
        finally
        {
            lock (_gate)
            {
                if (IsPending(key, completion.Task))
                {
                    _pending.Remove(key);
                }
            }
        }
    }

    public bool TryGet(TKey key, [MaybeNullWhen(false)] out TValue value)
    {
        lock (_gate)
        {
            if (_entries.TryGetValue(key, out var entry))
            {
                if (!IsExpired(entry))
                {
                    CommonMetrics.CacheHits.Add(1, new KeyValuePair<string, object?>("cache", _options.Name));
                    value = entry.Value;
                    return true;
                }

                _entries.Remove(key);
            }
        }

        CommonMetrics.CacheMisses.Add(1, new KeyValuePair<string, object?>("cache", _options.Name));
        value = default;
        return false;
    }

    public void Set(TKey key, TValue value)
    {
        lock (_gate)
        {
            _pending.Remove(key);
            Store(key, value);
        }
    }

    private bool IsPending(TKey key, Task<TValue> task) => _pending.TryGetValue(key, out var current) && ReferenceEquals(current, task);

    private void Store(TKey key, TValue value)
    {
        var size = _sizeOf?.Invoke(value) ?? 0;
        if (_options.MaxBytes is { } maximum && size > maximum)
        {
            return;
        }

        _entries[key] = new RuntimeCacheEntry<TValue>(value, _time.GetUtcNow(), size);
        Trim();
    }

    public bool Invalidate(TKey key)
    {
        lock (_gate)
        {
            _pending.Remove(key);
            return _entries.Remove(key);
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _pending.Clear();
            _entries.Clear();
        }
    }

    private bool IsExpired(RuntimeCacheEntry<TValue> entry) =>
        _options.Lifetime is { } lifetime && _time.GetUtcNow() - entry.Created >= lifetime;

    private void RemoveExpired()
    {
        foreach (var key in _entries.Where(pair => IsExpired(pair.Value)).Select(pair => pair.Key).ToArray())
        {
            _entries.Remove(key);
        }
    }

    private void Trim()
    {
        RemoveExpired();
        while ((_options.MaxEntries is { } maxEntries && _entries.Count > maxEntries)
               || (_options.MaxBytes is { } maxBytes && _entries.Values.Sum(entry => entry.Size) > maxBytes))
        {
            var oldest = _entries.MinBy(pair => pair.Value.Created);
            _entries.Remove(oldest.Key);
        }
    }
}
