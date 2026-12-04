using Laneforge.Host.Features.Radar.Models;
using Laneforge.Host.Features.Radar.Options;
using Laneforge.Host.Abstraction.Radar;

namespace Laneforge.Host.Features.Radar.Services;

[SingletonService(typeof(ILaneContentCache))]
internal sealed class LaneContentCache(IOptions<RadarOptions> options) : ILaneContentCache
{
    private const string MergeBaseKind = "merge-base";
    private const string CommitKind = "commit";
    private const string ParentsKind = "parents";
    private const string WorktreeKind = "worktree";
    private const int EntryOverhead = 64;
    private const int LargestShareOfBudget = 8;

    private readonly Lock _lock = new();
    private readonly Dictionary<string, LinkedListNode<LaneContentCacheEntry>> _entries = new(StringComparer.Ordinal);
    private readonly LinkedList<LaneContentCacheEntry> _recency = new();
    private long _size;

    public async Task<string> GetMergeBaseAsync(
        string repositoryPath,
        string baseCommit,
        string headCommit,
        Func<CancellationToken, Task<string>> load,
        CancellationToken cancellationToken)
    {
        var key = Key(MergeBaseKind, repositoryPath, baseCommit, headCommit);
        if (TryGet(key, null, out var cached) && cached is not null)
        {
            return cached;
        }

        var loaded = await load(cancellationToken);
        Store(key, loaded, null);
        return loaded;
    }

    public async Task<string?> GetCommittedFileAsync(
        string repositoryPath,
        string commit,
        string path,
        Func<CancellationToken, Task<string?>> load,
        CancellationToken cancellationToken)
    {
        var key = Key(CommitKind, repositoryPath, commit, path);
        if (TryGet(key, null, out var cached))
        {
            return cached;
        }

        var loaded = await load(cancellationToken);
        Store(key, loaded, null);
        return loaded;
    }

    public async Task<IReadOnlyList<string>?> GetCommitParentsAsync(
        string repositoryPath,
        string commit,
        Func<CancellationToken, Task<IReadOnlyList<string>?>> load,
        CancellationToken cancellationToken)
    {
        var key = Key(ParentsKind, repositoryPath, commit, string.Empty);
        if (TryGet(key, null, out var cached) && cached is not null)
        {
            return cached.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        }

        var loaded = await load(cancellationToken);
        if (loaded is not null)
        {
            Store(key, string.Join(' ', loaded), null);
        }

        return loaded;
    }

    public async Task<string?> GetWorktreeFileAsync(
        string fullPath,
        Func<CancellationToken, Task<string?>> load,
        CancellationToken cancellationToken)
    {
        var key = WorktreeKey(fullPath);
        var info = new FileInfo(fullPath);
        if (!info.Exists)
        {
            Remove(key);
            return await load(cancellationToken);
        }

        var stamp = new LaneFileStamp(info.LastWriteTimeUtc, info.Length);
        if (TryGet(key, stamp, out var cached))
        {
            return cached;
        }

        var loaded = await load(cancellationToken);
        Store(key, loaded, stamp);
        return loaded;
    }

    public void InvalidatePath(string fullPath, bool includeChildren)
    {
        var key = WorktreeKey(fullPath);
        lock (_lock)
        {
            RemoveLocked(key);
            if (!includeChildren)
            {
                return;
            }

            var prefix = key.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            foreach (var child in _entries.Keys.Where(candidate => candidate.StartsWith(prefix, StringComparison.Ordinal)).ToArray())
            {
                RemoveLocked(child);
            }
        }
    }

    private bool TryGet(string key, LaneFileStamp? stamp, out string? value)
    {
        lock (_lock)
        {
            if (_entries.TryGetValue(key, out var node) && node.Value.Stamp == stamp)
            {
                _recency.Remove(node);
                _recency.AddFirst(node);
                value = node.Value.Value;
                return true;
            }

            RemoveLocked(key);
            value = null;
            return false;
        }
    }

    private void Store(string key, string? value, LaneFileStamp? stamp)
    {
        var budget = options.Value.ContentCacheBytes;
        var size = ((long)key.Length + (value?.Length ?? 0)) * sizeof(char) + EntryOverhead;
        lock (_lock)
        {
            RemoveLocked(key);
            if (size > budget / LargestShareOfBudget)
            {
                return;
            }

            _entries[key] = _recency.AddFirst(new LaneContentCacheEntry(key, value, stamp, size));
            _size += size;
            while (_size > budget && _recency.Last is { } oldest)
            {
                RemoveLocked(oldest.Value.Key);
            }
        }
    }

    private void Remove(string key)
    {
        lock (_lock)
        {
            RemoveLocked(key);
        }
    }

    private void RemoveLocked(string key)
    {
        if (_entries.Remove(key, out var node))
        {
            _recency.Remove(node);
            _size -= node.Value.Size;
        }
    }

    private static string Key(string kind, string repositoryPath, string commit, string path) =>
        string.Join('\n', kind, repositoryPath, commit, path);

    private static string WorktreeKey(string fullPath) => string.Join('\n', WorktreeKind, Path.GetFullPath(fullPath));
}
